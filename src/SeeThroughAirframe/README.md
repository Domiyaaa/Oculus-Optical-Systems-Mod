# See-Through Airframe

Nuclear Option BepInEx mod that adds a helmet-projected FLIR display with angular HMD sizing, configurable cockpit see-through modes, feed-metered single-target auto exposure, visual IR glow, target outlines, a true mesh-contour renderer, a target-tracking targeting pod HUD, turret gimbal limits and plan view, and a full in-game settings and crosshair editor.

**Version:** 6.7.0-beta.8  
**Game:** Nuclear Option 0.34.6  
**Loader:** BepInEx 5.4.x (x64)  
**Tested with:** Unity 2022.3.62f2 / URP 14.0.12

### 6.7.0-beta.8 highlights

- **Shattered-aircraft fire fixed:** `airFire1Smoke`, `airFire1Flames`,
  `fire_ammo`, `fire_med`, `fire_ufo`, and `smoulder` effects from broken-apart
  aircraft are excluded from the HMD mask and remain normal scene fire. The
  large white supernova no longer appears after an aircraft shatters.
- **Heat-blur size gate:** engine heat blur is skipped by the mask when its
  projected screen size exceeds `Effect Mask Max Heat Blur Size` (default
  0.75), so close-range heat blur stays normal instead of covering the feed.
- **FOV-aware projected size:** the mask size metric now includes the feed
  camera FOV, so close fire/heat-blur quads are measured correctly.
- **Deduplicated diagnostics:** effect names in F11/JSON reports are unique and
  show up to 16 sources.

### 6.7.0-beta.7 highlights

- **Hollow/square smoke fixed:** alpha-shaped smoke now uses its texture alpha silhouette instead of multiplying alpha by dark RGB. Additive flames use RGB shape. The correct `mainTexture`/`_MainTex` is preferred over detail maps.
- **Adaptive effect-mask resolution:** the mask renders at half feed resolution below roughly 4x zoom and full feed resolution above roughly 5x zoom, keeping high-zoom effects sharp.
- **Damage/missile smoke excluded:** damage, missile, rocket, explosion, flare, and chaff smoke stays as normal scene smoke by default instead of becoming a giant HMD thermal blob. `Effect Mask Damage/Missile Smoke` opts back in.
- **HMD-only thermal effect mask:** smoke, afterburner flames, heat haze, contrails, air wake, and KROP effects are drawn as a soft feed-only silhouette. Hot and cold effects use separate mask channels: wingtip vortices, air wake, contrails, and cool smoke invert polarity instead of being forced hot.
- **10 km effect range:** effects fade from 9 km and are hidden beyond 10 km.
- **KROP support:** KROP 1.1.2 contrails, air wake, smoke, fireballs, and related effects are supported; trail and line renderers are included in addition to particles and meshes.
- **Own-aircraft policy:** own afterburner and heat haze appear in the HMD; own smoke and fire stay hidden while FLIR is active.
- **Zoom diagnostics:** F11 and JSON reports show requested zoom, base FOV, feed FOV, effective zoom, and FOV clamp state. Requested zoom is clamped to the achievable feed FOV.
- **Marker zoom:** target markers grow with world size and zoom instead of stopping at the fixed 0.14 screen-size clamp.
- **Diagnostics:** F11 and JSON reports include effect-mask texture/shape summaries, excluded-source names, hidden-mesh counts, mask resolution, KROP effect names, and crosshair source/default data.
- **Carried beta.6 fixes:** sky-independent auto exposure, crosshair shape reporting, preset fallback, and target-mask/crosshair feed-camera timing remain.

### 6.5.0 highlights

- **Crosshair Editor landing page:** F8 now opens in Simple mode on the Crosshair Editor page and Marker Builder sub-tab, with Crosshair Editor, Gun Sight, and Presets tabs.
- **Crosshair Editor apply:** Apply Marker is available directly on the Crosshair Editor page. It saves the preset and config, rebuilds the texture, and selects CustomTexture.
- **Editor-local mode:** F8’s Simple/Advanced switch no longer changes the F10 settings mode.
- **Startup plays once per aircraft:** `L` view changes, cockpit re-entry, and AR Canopy toggles no longer replay the startup animation. `EveryEntry` now means explicit FLIR entries only.
- **Custom startup SFX:** optional OGG/WAV/MP3 startup sound from `BepInEx/plugins/SeeThroughAirframe/startupSFX`, routed through the game Interface mixer. Disabled by default.
- **SFX controls:** F10 Startup lists supported files and provides a test button; the F11 Debug Center has the reload button.

### 6.4.1 highlights

- **Base target selector restored:** the mod no longer deactivates `CombatHUD.iconLayer` and no longer hides the base `targetDesignator`, target arrow, target text, or target info. The base target selection and target-list menu now work in both HMD and AR Canopy.
- **Non-destructive marker handling:** marker de-duplication via deactivating the whole icon layer was removed. The reference HUD and feed markers no longer suppress the base targeting layer.

### 6.4.0 highlights

- **Base damage and weapon UI restored:** the AR Canopy reference HUD now preserves the game's `StatusDisplay` damage panel and the base weapon/countermeasure/capacitor panel. The custom station strip and custom weapon panel are removed, and the radial weapon wheel is left untouched.
- **Tracking rebuilt:** `CoffinTargetTracker` is deleted. AR Canopy contacts now mirror the base game HUD marker list and faction tracking database, with last-known retention instead of radar-scan rebuilds.
- **Aircraft IR fill removed:** FLIR silhouette fill now applies only to ground vehicles, ships, and optional buildings. Aircraft keep contour outlines but no silhouette fill.
- **Gunsight SHOOT fixed:** SHOOT now appears when the lead/trail reticle is over the aircraft, not when the pipper is aligned with the boresight. Range and aim rules still follow the base game.
- **Marker de-duplication (historical 6.4.0 note):** this early pass deactivated the base icon layer; 6.4.1 replaced that with target-selector-safe preservation. Beta 6.7 uses alpha-only hiding.
- **F8 editor reworked:** Advanced is the first page. Marker Builder, Custom PNG, Contour, and AR Canopy Markers are Advanced sub-pages. Gun Sight, TGP, and Presets remain top-level tabs. Simple mode shows only Gun Sight and Presets.
- **Crosshair sizing fixes:** Dot markers use a dedicated Size control and are clamped; legacy oversized dots are corrected. Gun sight boresight/pipper size and thickness are clamped for readability.

### 6.3.3 highlights

- **Stable tracking:** detected contacts are now held for four seconds after the last detection and drawn at their last known position instead of blinking out when a radar, EOTS, or datalink sample is missed.
- **Stable marker slots:** previously drawn markers keep their slot at the marker cap, locked targets always keep a slot, and the screen-edge cull margin is widened so markers no longer pop in and out while manoeuvring.
- **Stable HMD outlines:** target-outline candidates are retained across scans, and line of sight must stay blocked for 0.3 seconds before an outline hides. Observed targets always use their live position.
- **Stable silhouettes and contours:** mask units are held for a short grace period and the last rendered mask is reused when an update momentarily produces no units, preventing single-frame fill dropouts.
- **Tracking diagnostics:** the tester report and Sensors card now show held contact, outline, and mask-unit counts.

### 6.3.2 highlights

- **Animated speed/altitude tapes:** vertical tapes now scroll continuously with smoothed values instead of jumping one tick at a time; the digital boxes use the same smoothed values.
- **Gunsight target fix:** the gun pipper, target designator, locked marker, and target data now all prefer the current weapon target list, so the pipper no longer follows a stale pod target.
- **Base-game gating:** the gun sight only appears with a gun selected and ammo available, hides when target position is inaccurate or the aim point is invalid, uses the base 75% shoot-range rule, and shows the target cue and connector line.
- **Zoom tracking:** target and ballistics projection are recomputed every frame, keeping the pipper attached through `=/-` zoom changes.
- **GUN cue:** a small GUN label confirms the gunsight is active.

### 6.3.1 highlights

- **HMD-first menus:** the Simple focus is now the helmet-mounted FLIR display, not AR Canopy.
- **HMD FLIR page:** Simple mode replaces the old HUD page with HMD window size, offsets, FOV, opacity, feed resolution, frame, and colors.
- **Color presets included:** global Color Preset, one-click Green/Blue/Orange/White/Red/Custom buttons, and HMD Frame Color sit directly on the HMD FLIR page.
- **HUD Builder removed:** the F8 HUD Builder tab, drag preview, layout system, layout config, and saved-layout handling are deleted.
- **Streamlined F8:** Simple shows Markers, Gun Sight, and Presets. Advanced adds TGP and Advanced. No HUD Builder tab remains.
- **AR Canopy remains optional:** the AR Canopy tab stays in Advanced, moved to the bottom group, with the Reference HUD kept as an option under Canopy HUD.
- **Gunsight behavior:** custom boresight/pipper visuals remain, but lead/trail always follows the base Nuclear Option gun sight / lag pip setting.
- **Presets retargeted:** Recommended, Minimal HMD, Performance, Cinematic, and visual-default presets now focus on HMD geometry and visuals.
- **F1 cleanup:** the HUD Builder shortcut is removed; Crosshair Settings opens the Markers page.

### 6.3.0 highlights

- **Simple mode by default:** F10 now opens to a curated six-tab Home/HUD/Vision/Targets/Controls/Help layout instead of the full sixteen-tab catalog.
- **Simple / Advanced switch:** one click reveals the complete detailed settings menu. Search works in both modes with BASIC/ADVANCED badges.
- **Home dashboard:** master switches, current-state summary, and one-click Recommended, Minimal HUD, Performance, Cinematic, and visual-default presets.
- **Presets preserve controls:** presets change only HUD, visual, and performance settings; keybinds and HOTAS assignments are never replaced.
- **Curated Simple pages:** only the most useful AR Canopy, Reference HUD, target, pod, ODS, vision, and binding settings appear.
- **Streamlined F8 editor:** tabs are now HUD Builder, Markers, Gun Sight, TGP, Presets, and Advanced. Simple mode hides TGP and Advanced.
- **Merged marker and gun pages:** AR Canopy markers and gun sight each get their own focused page instead of sharing one dense editor.
- **Advanced editor:** crosshair marker composition, PNG import, and contour masking move under Advanced.
- **F1 quick menu:** adds a direct HUD Builder shortcut.

### 6.2.0 highlights

- **HUD Builder:** new F8 tab with draggable component preview, per-component enable/offset/scale/opacity, style reset, and JSON preset save/load/delete.
- **Gunsight overhaul:** the Reference HUD now draws the boresight, lead/trail pipper, connector line, SHOOT cue, and out-of-range cue. `GameSetting` follows the base Nuclear Option lead/lag option.
- **Live target designator:** selected/locked targets get a corner-bracket designator projected every frame through the main camera, so it tracks through `=/-` zoom changes.
- **Target telemetry:** TTG and ETA use real range and closure speed; invalid targets show dashes.
- **Vertical speed/altitude tapes:** heading-style rotary tapes now scroll up/down beside the speed and altitude readouts and fade at the ends.
- **Alpha fix:** AoA is smoothed, displays one decimal place and a degree symbol, and hides when stationary on the ground.
- **Brighter ladder:** pitch rungs are brighter with a higher minimum opacity; angle numbers remain intentionally dim.
- **Grouped countermeasures:** IR flares, chaff, and jammer entries are grouped together with counts/charge.
- **Streamlined weapon panel:** clearer current-weapon block, grouped countermeasures, capacitor, and numbered station strip with active highlighting.
- **Compact ODS:** ODS defaults to a smaller, tighter panel; the original full-size ODS remains available through the Compact toggle.
- **Distinct aircraft layouts:** Tomcat, Viper, Hornet, Herc, Thunder, and Generic use different tape widths, ladders, bank styles, element sets, data blocks, and weapon-panel positions.

### 6.1.1 highlights

- **Camera hotfix:** Reference HUD suppression no longer hides the game's `RadialMenu` root. The base-game radial menu was leaving `menuObject` active, which made `RadialMenuMain.IsInUse()` block cockpit mouse-look on first spawn.
- **Base-game units:** speed, altitude, radar altitude, vertical speed, ranges, and marker ranges now use `UnitConverter`, so Metric and Imperial match the Nuclear Option settings menu exactly.
- **Weapon panel:** new base-HUD-style panel with countermeasure icon/count, selected weapon icon/name/ammo, reload bar, capacitor bar, and an active-station selector strip.
- **Target telemetry:** TTG and ETA now use real range and closure speed, with dashes when no valid target exists.
- **Three-line target labels:** pixelated labels now use separate small Name, Type, and Range lines instead of one large merged string.
- **Pitch-ladder fading:** each rung fades with distance from the horizon and screen edge; angle numbers are smaller and much lower contrast.
- **Performance block under speed:** MODE, G, M, and A now sit under the speed box instead of the far-left screen edge.
- **Off-boresight information:** heading, speed/altitude, data blocks, weapon panel, and target markers stay visible while looking far left or right. Attitude symbology hides cleanly instead of removing the whole HUD.
- **Distinct aircraft layouts:** Tomcat, Viper, Hornet, Herc, Thunder, and Generic now use different tape widths, ladders, bank styles, element sets, data blocks, and weapon-panel positions.

### 6.1.0 highlights

- **Game-style HUD anchoring:** HUD center, pitch ladder, horizon, bank, and FPM now follow the base game `FlightHud` math using the cockpit boresight point projected through `CameraStateManager.mainCamera`, with smoothed state to remove jitter.
- **Animated heading tape:** continuous 5-degree ticks and 10-degree labels that slide smoothly and fade at both tape edges.
- **Real HUD geometry:** anti-aliased line rendering for the pitch ladder, horizon, bank scale, boxes, and markers instead of jagged white textures or ASCII rung strings.
- **Base HUD replacement:** when the Reference HUD is active on the canopy, the game flight HUD, combat markers, target info, and weapon panels are hidden; warnings, chat, kill feed, and the RWR threat list stay visible and the game HUD is restored on exit.
- **F8 target markers:** the reference HUD draws map-visible contacts with the existing F8 AR Canopy marker shapes, colors, size, thickness, gap, labels, friendly/ground filters, and lock styling.
- **Streamlined layouts:** cleaned-up Information and Declutter modes with edge-aligned data blocks, stable speed/altitude boxes, and reduced clutter.
- **Styles and fonts:** Tomcat, Viper, Hornet, Herc, Thunder, and Generic layouts with auto aircraft mapping plus Smooth, Pixelated, or Auto fonts.
- **Reference HUD config:** enable, style, font, density, scale, opacity, color, offsets, pixel scale, and token=Style overrides. Off by default.

### 5.0.2 highlights

- **Map-visible targets only:** silhouettes no longer use the raw unit registry; only spotted tracking entries, target-list units, and active game HUD markers qualify.
- **Line-of-sight filtering:** `Target Mask Require Line Of Sight` hides silhouettes and contours for targets blocked by terrain or objects.
- **Active-LOD silhouettes:** `IR Silhouette Active LOD Only` stops zoom-time LOD ghosting; culled targets still fall back to all renderers.
- **Faster LOD refresh:** target mask renderer lists rebuild every 0.2 s.
- **Diagnostics:** F11/report show map-visible units, LOS-rejected units, and active-LOD state.

### 5.0.1 highlights

- **Fixed target mask overwrite:** removed the legacy target-contour block from `ApplyGlobals` that replaced the 5.0 target mask texture with `Texture2D.blackTexture` every frame.
- **Silhouette and contour now use the 5.0 two-channel mask:** `UpdateTargetMask` is the only writer of the target mask texture and its fill/outline globals.
- **No other visual changes:** the full-resolution mesh fill and 1–4 px outline paths remain the same.

### 5.0.0 highlights

- **Unified target mask rewrite:** IR silhouette fill and target contour now share one full-resolution two-channel mesh mask.
- **Silhouette fills the mesh:** R channel coverage fills the target mesh with white in WHOT and black in BHOT, with a one-pixel edge threshold and no multi-tap feathering.
- **Contour outlines the mesh:** G channel coverage produces a 1-4 pixel mesh outline using the configured contour color and opacity.
- **Culled renderers included:** the mask draws target meshes even when the game has disabled them for normal rendering.
- **Performance mode fixed:** contours are no longer disabled by the feed performance path.
- **Scopes:** IR Silhouette Scope and Target Contour Scope select SelectedTarget, TargetList, or AllKnown independently.
- **No HUD blob fallback:** silhouette rendering is purely mesh-based again.

### 4.9.15 highlights

- **IR mask draws culled renderers:** the silhouette pass no longer skips renderers disabled by game culling, so `IR drawn` can exceed zero for targets the normal camera hides.
- **Default HUD marker units:** IR silhouette collection now includes the game CombatHUD marker list, matching the units that actually have default crosshairs.
- **IR Silhouette Buildings:** optional building fill, off by default.
- **IR Silhouette HUD Fill:** soft IR fills at the default unit markers, independent of the mesh mask.
- **Diagnostics:** F11 and reports show IR drawn, HUD fill markers, buildings, and preview/flip state.

### 4.9.14 highlights

- **IR silhouette render fix:** mask fade materials now receive the mask view-projection matrix explicitly, and the active RenderTexture is restored after the mask command buffer. This prevents an empty or black silhouette mask on D3D11.
- **IR mask diagnostics:** F11 and JSON reports show units, renderers, drawn renderers, active state, preview state, and flip state.
- **IR Mask Preview:** debug view that draws the raw silhouette mask over the feed.
- **IR Mask Flip Y:** independent flip correction for the silhouette mask.
- **Cricket fix retained:** `cockpit_R`, WSO, headrest, and `cockpit_` objects remain classified as interior.
- **Splash opacity retained:** default 0.8.

### 4.9.13 highlights

- **Cricket cockpit shell fix:** `cockpit_R`, WSO, headrest, and other `cockpit_` objects are now classified as interior. The rear cockpit panel remains opaque in the cockpit view instead of letting the FLIR feed show through it.
- **IR silhouettes restored on targets:** the mask now merges `UnitRegistry`, target-outline candidates, the aircraft target list, and the CombatHUD target list. The local aircraft is excluded. Missing registry entries no longer disable the silhouette layer.
- **IR diagnostics:** F11 and the log report silhouette units, renderers, active state, and mask size.
- **Oculus splash opacity:** new `Startup Splash Opacity` setting, default 0.8, so the logo no longer dominates the display.
- **Classification logging:** `Log Renderer Report` now prints each feed-hidden renderer's transform path and interior/exterior classification.

### 4.9.12 highlights

- **Own-aircraft internals removed from the feed:** cockpit shells, seats, crew, displays, controls, doors, and canopy glass are now classified as interior and excluded from the FLIR feed camera.
- **Ejection seats no longer clip:** interior renderers stay enabled for the cockpit camera while exterior renderers are feed-only during AR Canopy.
- **Per-camera isolation:** feed, cockpit, and normal camera states are applied separately, so render order no longer leaves seats or cockpit panels hidden.
- **Oculus startup splash:** `Oculus.png` appears over the HMD while the FLIR startup animation plays, then fades out immediately when the animation ends.
- **Splash settings:** `Startup > Show Startup Splash`, `Startup Splash Scale`, and `Startup Splash Fade`.
- **Diagnostics:** isolation logs and F11 now report interior/exterior feed-hidden counts and splash state.

### 4.9.11 highlights

- **100 Hz HMD crosshairs:** target brackets now republish screen positions every 10 ms by default, independent of the FLIR feed refresh. They track smoothly even when the feed texture is running at 30 Hz.
- **Two-rate target tracking:** candidate collection and line-of-sight checks stay on the slower `Target Outline Update Rate`, while cached candidates publish positions at the new crosshair rate.
- **New setting:** `Targets > HMD Crosshair Update Interval`, default 10 ms, range 5–100 ms.
- **Diagnostics:** F11 shows the crosshair interval, and performance logs include `crosshairMs`.

### 4.9.10 highlights

- **Light Amp night-to-day:** brightness target raised to 0.82, max gain to 256, gamma minimum to 0.40, black lift to 0.04, and intensity to 1.1. Dark night terrain now resolves to readable daylight levels instead of clamping near black.
- **Light Amp Night Boost:** new post-tone exposure multiplier, default 1.25, configurable up to 4.0. It fades out automatically in brighter scenes so daylight does not blow out.
- **Migration:** existing Light Amp configs are moved from the old night defaults to the new daylight defaults without overwriting custom values.

### 4.9.9 highlights

- **Polarity sky:** FLIR background is now pure black in White Hot and pure white in Black Hot, with no gray black-level lift. CCTV and Light Amp keep the normal game skybox.
- **Game render distance:** removed `FLIR Far Clip` and the 20 km feed clamp. The feed camera now uses the game camera's far clip exactly, so distant terrain and map geometry render normally.
- **HMD Opacity:** dims the whole HMD again, including the sensor image. Sensor Feed Opacity remains an extra feed-only multiplier; AR Canopy stays opaque.
- **AR Canopy own aircraft:** the player aircraft exterior now renders through the FLIR feed while AR Canopy is active, and its unfiltered cockpit-camera copy is hidden.
- **IR silhouettes restored:** aircraft, ground vehicles, and ships get polarity-colored silhouette fills with a polarity-inverted rim. No thermal glow, fire, flares, afterburner, or engine/body glow.

### 4.9.8 highlights

- **F-22 / KingRaptor canopy support:** canopy selection now uses canopy renderer names instead of a glass-only material match, so AR Canopy dead pixels work on both the F-22E and CI-22.
- **Persistent HMD dead-pixel mask:** HMD/TGP dead pixels are generated once per nuke and sampled from a fixed normalized mask. Zooming no longer reorganizes the pattern.
- **Solid black dead pixels:** removed the white/contrast outline from both the canopy decal shader and the HMD/TGP feed path. Dead pixels are plain black blocks.
- **Thermal signatures disabled:** aircraft/ground/ship silhouettes, engine/body glow, fire/heat haze, afterburner, flare, explosion, and thermal contour overlays are disabled. The IR Glow tabs are hidden.
- **Canopy placement:** AR Canopy decals use the canopy glass region and interior canopy surface, so they no longer appear on the floor, dashboard, seat, or stick.

### 4.9.7 highlights

- **Solid black dead pixels:** removed the white/contrast outline from both the canopy decal shader and the HMD/TGP feed path. Dead pixels are now plain black blocks, matching real sensor defects.
- **Correct canopy glass surface:** AR Canopy dead pixels now sample only the transparent canopy glass renderer, not the `canopy_int` cockpit interior shell. Pixels no longer appear on the floor, dashboard, seat, or stick.
- **No interior placement fallback:** removed the in-cockpit plane fallback. If a valid canopy glass surface is not found, canopy decals are disabled and logged instead of being placed inside the cockpit.
- **Occlusion preserved:** decals stay depth-tested behind the dashboard, seat, and frame.
- **HMD/TGP:** solid black pixels with no outline, still permanent and clipped to the display window.

### 4.9.6 highlights

- **Canopy-attached dead pixels:** AR Canopy dead pixels are now sampled on the actual canopy glass meshes and rendered as screen-sized decals parented to the glass, so they move with the canopy instead of floating on the camera-facing feed quad.
- **Permanent sensor damage:** nuke dead pixels no longer fade with the distortion. They persist across zoom, vision-mode changes, and AR Canopy/HMD/TGP switching until the player enters a new aircraft or uses Clear Sensor Damage.
- **Random damage pattern:** the old one-cell-per-band pattern is replaced by a random scatter. AR Canopy uses area-weighted random canopy-glass points; HMD/TGP use a random per-cell hash.
- **HMD persistence:** HMD and TGP dead pixels share the permanent damage state and remain inside their display windows.
- **Canopy masking:** the canopy decals are depth-tested, so the dashboard, seat, stick, and canopy frame occlude them correctly.
- **AR Canopy startup pixelation:** the large-HMD fast path now applies the startup pixel grid, so FlickerPixel, PixelFade, FadeAndPixel, BlindsStatic, and ScanlinePixel actually pixelate in AR Canopy.
- **No environment masking:** the experimental WHOT/BHOT sky/terrain environment mask is not included.

### 4.9.5 highlights

- **Dead pixels on the canopy feed:** nuke dead pixels now render on the AR Canopy feed surface instead of a full-screen overlay. The dashboard, seat, stick, and canopy frame occlude them naturally.
- **Zoom-stable dead pixels:** dead-pixel size is measured in screen pixels and their pattern is anchored to the display window, so digital zoom, adaptive feed resolution, and AR Canopy overscan do not change or move them.
- **AR Canopy startup pixelation:** the large-HMD fast path now applies the startup pixel grid, so FlickerPixel, PixelFade, FadeAndPixel, BlindsStatic, and ScanlinePixel actually pixelate in AR Canopy instead of only flickering.
- **Fast-path parity:** startup UV processing is shared by the full and fast paths, which also restores digital-zoom pixelation in AR Canopy.

### 4.9.4 highlights

- **Screen-space dead pixels:** nuke dead pixels are now a final screen-space sensor overlay drawn after the 3D feed and internal cockpit glass, then under the HUD. They remain visible on AR Canopy instead of being washed out by the glass.
- **Corrupted unit markers:** AR Canopy displayed unit markers, names, FRIENDLY/LOCKED tags, and crosshairs now jitter with pixel-grid snapping, flicker, and occasionally drop labels during nuke distortion.
- **Dead-pixel defaults:** `Dead Pixel Count` and `Dead Pixel Size` default to 120 and 4, with the F10 guide, Reset Nuke Defaults, and one-time migration updated.
- **Nuke fade transition:** the sensor-distortion shader now blends the distorted/pixelated UV back to the clean UV, and dead pixels fade by opacity instead of cutting from full strength to clear.
- **Diagnostics:** F11 Render/RT reports the active dead-pixel overlay source and rectangle.

### 4.9.3 highlights

- **AR Canopy nuke and startup:** the large-HMD fast shader path now applies startup reveal, sensor distortion, and dead pixels, so those effects work on the canopy feed.
- **20 km FLIR cutoff:** new `FLIR Far Clip` defaults to 20 km, removing distant smoke/cloud fill while keeping 15 km signatures. Particle-mask sources fade from 18–20 km.
- **Smoke fade-out:** fire, heat-haze, and smoke particle-mask silhouettes fade over `Smoke Fade Out` (default 1.5 s) after emission ends instead of popping.
- **Light Amp night-to-day:** max gain raised to 64, brightness target to 0.70, bloom to 0.50, black lift to 0.02, with a one-time migration.
- **Diagnostics:** F11 exposes the FLIR far clip, fast-path, startup, nuke, and particle-fade state.

### 4.9.2 highlights

- **Missile-data NEZ:** the custom AR Canopy / pod envelope now reads each weapon's `TargetRequirements` and calls `Missile.CalcRange`, so MIN, NEZ, and MAX match the selected missile and target instead of a synthetic fraction.
- **Instant menus:** F10 and F8 no longer use open/close animations. The Menu Animation settings and animator are removed; both windows open and close immediately.
- **AR Canopy startup fixed:** enabling AR Canopy now replays the configured startup reveal, and the AR Canopy HUD fades with the same reveal instead of appearing instantly.
- **Nuke fade-out:** nuke distortion and dead pixels now fade over a configurable `Nuke Fade Out` tail instead of ending at the duration boundary.
- **Particle-shaped thermal silhouettes:** fire and heat-haze particle systems render into the thermal mask with their actual texture shapes, edge feathering, and WHOT/BHOT rims instead of a radial dot.
- **Compact fire cores:** fire radius defaults to 15% with a 4 m cap; the particle silhouette carries the visible shape while the residual point core stays small.

### 4.9.1 highlights

- **Visible WHOT/BHOT silhouettes:** the thermal mask now stores a separate fill and shape channel. The fill scales with actual IR strength, while the rim stays full contrast: dark rim in White Hot, pale rim in Black Hot.
- **Fire is a thermal source:** ground fires, burning aircraft/vehicles/ships, aircraft fire effects, and afterburner flames now emit palette-correct IR glow.
- **Include Fire Effects** is on by default with `Fire Heat`, `Fire Radius Scale`, and `Max Fire Sources` controls.
- **Exhaust heat blur:** JetNozzle heat-haze particles and afterburner flame renderers now emit heat-haze/exhaust sources; exhaust and fire add local scanline shimmer.
- **Fire diagnostics:** F11/report and the log expose fire source counts, and the log reports thermal-mask unit/renderer/active counts.

### 4.9.0 highlights

- **Thermal Signature subsection:** F10 > IR Glow now groups detection range, full-strength range, airframe heat, edge feathering, flare glow, afterburner/exhaust heat, heat-haze brightness, and signature strength in one place.
- **10 km full-strength aircraft signatures:** thermal signatures keep full strength through 10 km and fade smoothly to the 15 km limit. Airframe silhouettes include wings and pylons and are independent of engine/IR-source detection.
- **Real IR strength scaling:** each aircraft’s silhouette opacity is driven by its actual IRSource, engine, throttle, afterburner, and burning heat, with a configurable 0.2 floor so cold aircraft remain faint but visible.
- **Opaque sensor image:** `HMD Window > Sensor Feed Opacity` defaults to 1.0. The world and its colored fire VFX can no longer bleed through the HMD feed; HMD Opacity still fades the HUD, frame, targets, contour, and gimbal.
- **Palette-correct fire:** burning aircraft, explosions, and ground fires render through the FLIR palette instead of showing orange/red RGB over the feed.
- **WHOT/BHOT glow inversion:** silhouette fill, edge, engine points, flare cores, and halos follow FLIR polarity. Black Hot uses a dark core with a pale halo so flares stay detectable; `Glow Follows Polarity` can be disabled for comparison.
- **Flare heat shimmer:** flares add a local scanline UV distortion and scanline pulse in the feed so they read as too hot for the sensor. `Flare Heat Distortion`, `Distortion Scanline Frequency`, and `Distortion Speed` tune it, including the large-HMD fast path.

### AR Canopy

AR Canopy is included in both the DX11 and Vulkan 4.9.8 packages. It renders the normal vision feed through the cockpit canopy while keeping the cockpit and normal game HUD fully visible.

- **What it is:** AR Canopy is not a gameplay mode and does not change G limits, blackout/GLOC, the flight model, damage, or physics.
- **Normal HUD stays visible:** the stock game HUD is never hidden, replaced, or recolored. Pitch ladder, horizon, FPM, heading, weapon panel, countermeasure panel, chat, kill feed, warnings, and normal target markers all remain active.
- **Normal vision mode drives the feed:** use the normal Off/FLIR/CCTV/Light Amp selector. There is no separate AR Canopy vision mode.
- **Activation:** `Enable AR Canopy` is a master switch on F10 > AR Canopy and is off by default. When enabled, it activates only in the local cockpit. AR Canopy is inactive while the targeting pod is active, so normal TGP behavior is unchanged.
- **Custom HUD overlay:** `Overlay AR Canopy HUD` is a second, independent F10 toggle and is also off by default. When enabled, it draws additively on top of the normal game HUD: circular speed and altitude gauges with Mach/G and RALT/VS, IAS buffet, target markers, NEZ/SHOOT, scalable ODS, gun sight, notch cues, and hitmarkers.
- **Canopy feed:** a full-view feed surface sits just beyond the cockpit interior and is depth-tested so the dashboard, seat, and canopy frame occlude it. `AR Canopy Feed Distance Mode = Automatic` measures the rendered cockpit radius; `Manual` uses `AR Canopy Feed Distance`. `AR Canopy Feed Overscan` prevents edge leakage. `AR Canopy Full-Resolution Feed` renders the feed at screen resolution; it defaults on for DX11 and off for Vulkan.
- **Targets:** detected enemy air and ground contacts, friendly units, and selected/locked targets use the marker styles and colors on F8 > AR Canopy. Detection follows the local faction's tracking data plus radar/EOTS contacts; `Include Undetected Targets` is an optional advanced override.
- **ODS:** optional AR Canopy side panel with its own enable, scale, side, vertical placement, opacity, and gauge gap. It draws only while `Overlay AR Canopy HUD` is enabled.
- **Colors and units:** AR Canopy speed, altitude, and ranges always match the Nuclear Option unit setting. When Colors > Color Preset is not Custom, the AR Canopy HUD, gauges, ODS, NEZ, and SHOOT colors follow that preset.
- **Gun sight:** with a gun selected, AR Canopy can draw its own boresight and lead/trail pipper. Lead and Trail follow the base `lagPip` behavior. The F8 AR Canopy page edits pip shapes, colors, sizes, line style, and snap distance.
- **NEZ/SHOOT:** locked targets show a configurable MIN/NEZ/MAX range tape and a flashing SHOOT cue only when the weapon envelope is satisfied and the weapon is compatible with the target. Guns keep SHOOT but do not show a NEZ tape.
- **F8 AR Canopy editor:** the page has only **Markers** and **Gun Sight** tabs. The previous Screens tab, feed tiles, 3D cockpit panels, aperture selection, bezel controls, canopy grid editor, and canopy grid files are removed.
- **No targeting pod changes:** normal targeting pod toggling, zoom, tracking, and HUD behavior are unchanged. AR Canopy suspends itself while the pod is active.

#### AR Canopy quick guide

1. Press **F10** and open the **AR Canopy** tab.
2. Leave `Enable AR Canopy` off to play with normal visuals.
3. Turn on `Enable AR Canopy` to overlay the current vision mode on the rendered canopy.
4. Leave `Overlay AR Canopy HUD` off for the feed only, or turn it on to add the custom gauges, markers, ODS, gun sight, and NEZ/SHOOT.
5. Use the normal vision keys to switch Off/FLIR/CCTV/Light Amp.
6. Press **F8** and open **AR Canopy** to edit markers and the gun sight.
7. If the canopy feed shows edge leakage, raise `AR Canopy Feed Overscan`. If cockpit geometry is clipped, use Manual feed distance and increase the distance slightly.

### 4.4.6 highlights

- **F10 subsections:** every tab now groups its settings into collapsible subsections with descriptions, setting counts, changed counts, per-subsection reset, and persisted expand/collapse state. The first subsection on each tab starts expanded; Expand All and Collapse All are available.
- **Clearer settings:** rows show units where known, a changed-from-default dot, and a Reset button. Tooltips include the description, current value, default, and range. A Modified Only filter and search breadcrumbs make large tabs easier to scan.
- **HOTAS capture redesign:** the Controls tab captures raw HOTAS buttons, 8-way hats, and d-pads. Analog axes are not offered. Buttons are checked across all devices before hats/d-pads, so a noisy gamepad or virtual device cannot steal a HOTAS button bind.
- **Capture confirmation:** a captured control shows Keep, Retry, and Cancel before it is committed. If a control is already held, the UI names it and asks for a different control or a release-and-press.
- **Device diagnostics:** the Controls tab lists every detected device with button/hat/d-pad counts, shows the last raw input and recent inputs, allows a per-device capture filter, and has a Copy button for clipboard diagnostics. No BepInEx log is required for testers.
- **Binding resilience:** bindings store the device GUID and hardware name; if the GUID changes after a reconnect, the hardware name is used as a fallback. The Controls tab flags duplicate HOTAS bindings.
- **No axis capture:** existing axis bindings, if present, are no longer offered for new binds. Keyboard and mouse capture remain available; the left mouse button is reserved for UI clicks.

### 4.4.5 highlights

- **Cockpit-wheel zoom performance:** the ODS panel fill/border textures are now built once at a fixed resolution and stretched to the current panel rect. Mouse-wheel cockpit zoom no longer rebuilds two per-pixel textures on every HMD-size change, which was the main source of the 30-60 ms stalls.
- **Optional large-HMD fast path:** when the projected HMD fills roughly half the viewport, the feed can switch to a simplified shader that keeps the thermal/CCTV/Light Amp palette and rounded window but skips frame glow, shadow, noise, scanlines, dead pixels, and per-pixel overlays. Full quality remains below the threshold.
- **New setting:** `HMD Window > Large HMD Fast-Feed Coverage` controls when the fast path engages (default 0.45). Lower values improve zoom performance; higher values keep more HMD detail; set to 1 to disable the fast path.

### 4.4.1 highlights

- **Stable no-crosshair branch:** 4.4.1 is the 4.4.0 known-good build plus the ODS sidecar cap. The persistent HMD crosshair layer, its standard-HMD `CoffinTargetTracker` scan, and the 4.5.2 Zoom Feed Hold are intentionally absent.
- **ODS sidecar cap:** the ODS is capped at 30% of screen width and 60% of screen height, and docks inside the HMD edge when the feed fills the screen.

### 4.4.0 highlights

- **AR Canopy is now a standard feature:** both the DX11 and Vulkan packages include the rendered-cockpit AR Canopy feed and optional additive HUD. The separate AR Canopy package is retired.
- **BHOT auto exposure fix:** automatic sky rejection detects the cold FLIR sky cluster, removes it from metering, and uses a neutral sky target when most of the view is sky. This prevents Black Hot from railing at +16 EV and 65k gain when looking into the sky.
- **Auto-exposure safety:** EV is clamped, polarity changes reset the AE loop, and the report/tester console show sky fraction, effective trim, scene/sky target mode, and EV-clamp state.
- **CanopyGrids removed:** the obsolete `CanopyGrids` folder is deleted on startup and install.

### 4.3.4 highlights

- **Permanent ground-physics fix:** FLIR no longer changes layers on objects with colliders or rigidbodies. Render-only objects keep their layer isolation; physics-bearing objects are hidden only during the FLIR camera render and restored immediately afterward.
- **FLIR feed throttle:** new `Feed Update Rate` defaults to **60 Hz on DX11** and **30 Hz on Vulkan**. The HMD and pod HUD remain at full frame rate.
- **Adaptive feed rate:** when frame time rises, the feed automatically steps down to 30 Hz, then 15 Hz, instead of continuing to pay for a full second scene render every frame. Configurable under F10 > FLIR.
- **Incremental thermal rebuild:** IR candidate scanning is time-sliced with a 1.5 ms budget per frame, so large missions no longer produce one 20–30 ms thermal scan. Effect scans are split across types and cached longer.
- **Isolation refresh:** the expensive full external-renderer scan now runs every 5 minutes instead of every minute; the aircraft hierarchy is scanned separately.
- **Diagnostics:** F11/JSON now report feed update rate, adaptive rate, effective feed rate, feed render count, and feed-hidden isolation count.
- **Vulkan 4.3.4:** same fixes with the Vulkan feed defaults.

### 4.3.3 highlights

- **Lower frame-time spikes:** own-aircraft isolation now scans the aircraft hierarchy instead of the whole scene, with only an occasional cached external-part refresh.
- **Cheaper IR updates:** per-unit IR source lists and transient effect scans are cached; thermal rebuilds no longer rescan the same objects every pass.
- **Less IMGUI work:** zoom, turret text, auto-exposure debug, and turret plan view only draw on Repaint events; plan-view reports refresh at 10 Hz and reuse their list.
- **Removed the duplicate feed copy:** the FLIR feed is sampled directly instead of being copied through a second full-screen RenderTexture every frame.
- **Fewer per-frame allocations:** ODS missile lists are reused, empty target arrays are shared, sensor-effect settings are a struct, and idle target/thermal/turret clear work is skipped when already clear.
- **Vulkan 4.3.3:** same optimizations with the 30 Hz performance-first feed throttle.

### 4.3.2 highlights

- **10 km auto-acquire limit:** pod auto-acquire now defaults to a **10 km** maximum range instead of the full TD/Contour range. `Auto Acquire Range` is configurable from 1 to 40 km.
- **Revealed contacts only:** `Auto Acquire Requires Map Contact` is on by default, so the pod only auto-locks enemies already revealed or tracked by your faction on the map. This stops auto-lock from grabbing distant unrevealed units.
- **Faster acquisition slew:** the target-change boost now bypasses slew smoothing and uses a stronger response and rate for new targets, so auto-lock snaps onto the target noticeably faster. Normal manual slew and steady-state tracking are unchanged.
- **Faster reacquisition:** the auto-acquire rescan interval is reduced from 0.25 s to 0.15 s.
- **Diagnostics:** F11 > Pod reports the auto-acquire range, contact-filter state, valid candidates, and contacts rejected by the map-reveal filter.
- **Vulkan 4.3.2:** same auto-acquire changes with the 30 Hz performance-first feed throttle.

### 4.3.1 highlights

- **Top-down ODS range scope:** default **10 km across**, outer ring at 5 km, inner ring at 2.5 km. Missiles move inward as they approach, with a center own-ship heading symbol and an inbound chevron for beyond-range contacts.
- **ODS alert color:** during a missile warning the ring, labels, and heading turn **red**, regardless of the normal preset. Missile markers brighten.
- **ODS preset follow:** ODS ring and text follow the active **Pod HUD Color Preset** by default. A manual ring-color override is still available.
- **Shaped ODS panel:** smaller default **26% × 52%**, rounded corners, and a smooth bottom-right transition into the HMD. Panel fill/border are generated once at a fixed resolution and stretched to the panel rect, so cockpit-wheel zoom does not rebuild them every frame.
- **Full TD Designator:** new default cursor for secondary enemies with acquisition gate, corner brackets, crosshair, center dot, lock state, and optional range/bearing/class text.
- **Contour-first selected target:** the selected/locked target uses the FLIR contour only. Other visible enemies in TGP mode get the full Designator. A compact fallback appears if the selected-target contour is disabled.
- **F8 TGP TD preview:** live preview showing the selected contour and secondary Designator cursors, with gate/corner/gap/line/dot/opacity/secondary-scale controls and element toggles.
- **Vulkan 4.3.1:** same ODS and TD changes with the 30 Hz performance-first feed throttle.

### 4.3.0 highlights

- **Onboard Defense System (ODS):** optional sidecar panel attached to the left edge of the active HMD display. It follows the HMD window and attaches to the targeting pod panel when the TGP is active.
- **Fixed compass rose:** 0 at the top, labels every 30°, ticks every 5°, and a blue box showing the aircraft’s current absolute heading.
- **Missile bearings:** incoming missiles are drawn as red markers at their absolute bearing on the outer ring with a red line from the center. Only missiles are shown in this version.
- **Minimal text:** no WPT/S/T block, NAV ERROR, ODS STBY, EXCL, ATTACK, MENU, RESET, or ON labels. No flare count because the game already displays it.
- **Idle and alert states:** dim while idle; full brightness and optional flash during a missile warning.
- **Off by default:** enable it in F10 > Onboard Defense. Side, width, height, overlap, opacity, colors, labels, line thickness, font scale, max contacts, and alert flash are configurable.
- **Hides with the display:** the ODS is hidden when the HMD/FLIR feed is off or not visible.
- **Vulkan 4.3.0:** same ODS feature with the 30 Hz performance-first feed throttle.

### 4.2.5 highlights

- **Cockpit zoom restored:** `Lock Cockpit FOV In TGP` is now off by default and is fully opt-in. When off, the plugin never writes camera FOV or `FOVAdjustment`, so the game's normal cockpit FOV and zoom controls work while the pod is active.
- **Safe FOV lock restore:** if the lock is enabled, the original `desiredFOV`, `FOVAdjustment`, and camera FOVs are captured and restored when the pod exits or the lock is disabled.
- **Fast pod slew:** fixed the tracking math that treated `TrackResponse` as a time constant. New defaults are 30 response, **240°/s** slew rate, and 0.05 s smoothing, with a 540°/s acquisition boost when the primary target changes.
- **Automatic defaults migration:** existing configs with the old 18 response, 60°/s rate, or cockpit FOV lock enabled are corrected once.
- **TD always renders:** target symbology is independent of `Pod HUD Lines`. The TD cursor draws on the target when visible, at the panel edge when off-panel, and at the pod LOS center with a `LOS` label when no target is locked.
- **Auto acquire fallback:** when the game target list is empty, the pod can acquire the nearest enemy near its line of sight as a provisional target. This never changes the game weapon target list. Press `U` to turn it into a manual pod lock.
- **TD diagnostics:** F11 > Pod reports target source (manual/auto/list/none), target-list count, TD projected/on-screen/behind state, screen point, effective slew rate, and acquisition boost.
- **Unchanged:** the fixed 30% Bottom Right panel, clipped pod HUD, game HUD visibility, night-vision passthrough, and Vulkan 30 Hz feed throttle.
- **Vulkan 4.2.5:** same fixes with the 30 Hz performance-first feed throttle.

### 4.2.4 highlights

- **Fixed pod HUD containment:** the pod panel now uses a fixed screen-space rectangle shared by the FLIR image and HUD. Text, boxes, reticles, and target cues are clipped to the pod and no longer spill across the screen when zooming.
- **Fixed zoom movement:** the pod panel no longer moves or resizes with zoom.
- **Smaller pod panel:** default Bottom Right, **30% screen height**, width capped at 34% of the screen with a 2% margin. F11 has 25/30/35/40% size presets.
- **Slew limits removed entirely:** no limit mode, no clamping, no limit warning, no F11 limit plot. The pod tracks without artificial azimuth/elevation limits.
- **Game night vision preserved:** normal in-game NV remains usable while the pod is active.
- **Cleaner lines:** pod edge cues default off and all pod lines are clipped to the panel.
- **Zoom range:** 1x to 40x only; the unintended 0.6x zoom-out state was removed.
- **Vulkan 4.2.4:** same fixes with the 30 Hz performance-first feed throttle.

### 4.2.3 highlights

- **Stable pod lock:** the pod keeps a locked primary target by Unit reference instead of re-picking targets. It aims at the unit centre of mass, uses zero lead for ground targets, and only changes primary with the target-cycle key. This removes the left/right drift.
- **HMD-independent pod camera:** pod position and rotation no longer fall back to the HMD/cockpit camera. The pod image stays aircraft/target-locked when looking around.
- **Static pod HUD:** the pod panel rectangle is cached and symbology is fixed-size. Text, boxes, TD cursor, and reticle no longer resize or move with pod zoom.
- **40x pod zoom:** pod maximum zoom is 40x minimum, independent of Optical Pod Aircraft Tokens. Pod zoom now uses the normal HMD Zoom Speed, Acceleration, Curve, and Smoothing controls.
- **YUIOP keybinds:** P toggles the pod, O cycles INFORMATION/DECLUTTER, U cycles the primary target, I cycles Pod HUD Lines, and Y resets the pod view. = / - and Home remain zoom controls.
- **Gimbal isolation:** the game turret/gimbal HUD is hidden while the pod is active, and all mod gimbal overlays are forced off inside the TGP.
- **TD and contour alignment:** the pod TD cursor is the contour target, with a 40 km adjustable TD/contour range and a TD-over-contour toggle.
- **TD cursor overhaul:** new built-in Diamond, Circle, Bracket, Chevron, Crosshair, and F8 Marker-texture styles. The Marker style is edited in the F8 Crosshair editor.
- **Pod HUD colors:** Text and Box colors, plus Green/Amber/White/Cyan/Blue/Red presets. Manual color changes switch to Custom.
- **Box default:** Pod HUD Boxes now defaults to **Text**, and group-panel boxes are sized from the actual text.
- **Vulkan 4.2.3:** Vulkan gets the same feature set with the 30 Hz performance-first feed throttle.

### 4.2.2 highlights

- **Game HUD stays visible:** the TGP no longer hides or modifies the game HUD. Only pod HUD lines are cleaned.
- **Clean pod HUD:** pitch ladder, HUD Density, permanent slew-limit bars, heading tape, CDI, and default bank scale were removed. New `Pod HUD Lines` mode: Essential, All, or None, with individual line toggles.
- **Configurable pod styling:** Smooth or Pixelated font, text/group boxes, box borders, text shadow, line thickness, and line opacity.
- **Manual pod zoom:** Auto Zoom removed. While the pod is active, the normal = / - keys change pod FOV and Home resets it. Pod HUD shows FOV and zoom.
- **All selected targets:** the pod reads the whole game target list, lists every selected target, and cycles a primary target with U. Target lead and primary preservation reduce straying.
- **Submode fix:** O cycles INFORMATION/DECLUTTER by default, with forced buttons in F11 and an INFO/DECL label in the pod.
- **TGP limit modes:** Off, Custom, and Full. Full slew-limit visualization moved to F11 > Pod; the pod HUD keeps only a transient SLEW LIMIT warning.
- **Corner placement:** Bottom Right by default at 65% scale, with Top/Bottom Left/Right and Center presets, scale, and margin.
- **TGP Master Tester:** F11 > Pod now includes pod line isolation, line test, target list/cycle, camera/zoom/limit plot, submode forcing, and diagnostics.
- **Vulkan 4.2.2:** the Vulkan package gained full 4.2.2 feature parity, including the TGP work, with a 30 Hz performance-first feed throttle. The legacy Vulkan 0.0.2 package remains separately archived.
- **Startup effects:** Mosaic Dissolve, Spiral Reveal, Scan Sweep, and Block Wipe removed. Added Flicker Pixel, Blinds Static, and Scanline Pixel combinations.

### 4.2.0 highlights

- **Targeting pod mode:** new head-fixed pod display with a larger HMD, selected-target tracking, and slew limits. Toggle with **P**; cycle **INFORMATION / DECLUTTER** with **O** in 4.2.0.
- **Target-locked camera:** the pod camera decouples from mouse look and keeps the selected target in view. When the target is destroyed or lost, the pod holds the last line of sight and shows `TRACK LOST`.
- **INFORMATION HUD:** flight path marker, waterline, pitch ladder, bank scale/pointer, heading tape, IAS/ALT/VS/Mach/G, navigation and target symbols, derived LANTIRN-style tracking labels, laser status, A-G range/time/LAR, and sensor status. The pitch ladder, bank scale, and heading tape were removed in 4.2.2.
- **DECLUTTER HUD:** LOS reticle, target overlay, FLIR contour, and slew limits only. Permanent slew limits were removed in 4.2.2.
- **Targeting Pod settings:** new F10 tab for pod HMD FOV/resolution, target tracking, limit modes, HUD color/scale, group toggles, units, laser code, and pod contour scope. Auto zoom was replaced by manual = / - zoom in 4.2.2.
- **Pod diagnostics:** F11 > Pod and JSON report fields for target, range, pod angles, slew error, camera FOV, WPT, and HUD draw time.

### 4.1.6 highlights

- **CCTV / Light Amp contour default:** the selected-target contour overlay now defaults to **All Known** targets in CCTV and Light Amp, so every known target is outlined in those wide-area modes. FLIR keeps **Selected Target** as its default. Both scopes remain configurable under F8 > Contour or F10 > Targets.

### 4.1.5 highlights

- **Factory Day/Night presets:** new installs and **Reset Day/Night Defaults** now use the captured Day and Night snapshots as the factory defaults. Existing tester presets are preserved.
- **Selected-target contour overlay:** introduced the contour overlay in FLIR, CCTV, and Light Amp, independently of the bracket/marker style. Configure it under F8 > Contour or F10 > Targets.
- **F8 Gap / Dash Count repair:** Gap only appears for shapes that use a gap; Dash Count only appears for Dashed Circle and Dashed Box. Marker preview and runtime texture rebuild immediately while editing.
- **Cross Ticks removed:** the picker no longer lists Cross Ticks. Legacy presets keep loading and are remapped to Cross automatically.
- **Full-color PNG markers:** PNG imports and PNG layers keep their own RGB by default. **Tint with target color** is now an optional toggle.
- **Unified Marker tab:** shapes, PNG import, PNG layers, tint, and Apply now live in one F8 tab. Contour stays separate.
- **Reset buttons:** every F10 config row and every F8 shape/contour/custom setting has a Reset control. Destructive defaults are never applied silently.
- **More startup animations:** Radial Sweep, Spiral Reveal, Mosaic Dissolve, Scan Sweep, Hologram, and Block Wipe join the existing startup effects. Spiral Reveal, Mosaic Dissolve, Scan Sweep, and Block Wipe were replaced in 4.2.2.

### 4.1.0 highlights

- **CCTV/Light Amp skybox:** both camera-style modes now render the actual game skybox; FLIR keeps its black thermal sky.
- **Full-color Light Amp:** Light Amp now amplifies the original scene colors instead of using a green luminance palette. `Light Amp Color` is an optional tint, default white.
- **Feed-only color preset isolation:** CCTV and Light Amp feeds are not affected by color presets. HUD frame, target markers, turret overlay, and zoom HUD still follow presets.
- **IR Glow repair:** thermal scanning now falls back to loaded units and merges the target list when the unit registry is empty or incomplete, with no-candidate diagnostics.
- **Night exposure floor:** auto exposure targets are clamped above the FLIR tone floor, so Night presets cannot drive exposure to black.

### 4.0.0 highlights

- **Vision modes:** Off, FLIR, CCTV, and Light Amp. F9 cycles modes; CCTV and Light Amp have direct rebindable keys.
- **CCTV:** full-color normal camera passthrough with CCTV tone, scanlines, noise, tint, and no IR/thermal processing.
- **Light Amp:** green amplified night vision with bright-pass bloom, scanlines, and automatic gain/gamma/brightness tuning every 1 second by default.
- **Vision tab:** dedicated F10 tab for mode selection, CCTV tone, and Light Amp auto-exposure settings.
- **Stronger explosion scanlines:** default strength raised to 0.7 with a base effect at 1x and full strength as zoom increases.
- **HUD behavior:** CCTV and Light Amp keep the HMD frame, zoom HUD, target markers, and turret overlay while disabling IR heat, thermal silhouettes, fireballs, and target contour masks.

### 3.2.4 highlights

- **Pixelated nuke wobble:** nuke distortion now breaks the feed into coarse blocks that visibly wobble, with an adjustable Distortion Pixel Size.
- **New nuke defaults:** 1.5 kt trigger threshold, 10 s duration, 15 Hz wobble, 40 dead pixels, 8 px distortion blocks, and Block style. Existing configs are migrated once to these values.
- **Dead-pixel styles:** Block, Speckle, and Cross shapes for post-nuke sensor damage.
- **Explosion scanline strength:** the adjustable strength and frequency controls are now labeled Explosion Scanline Strength/Frequency.
- **Reset Nuke Defaults:** restores the shipped nuke sensor preset from F10 > FLIR.

### 3.2.3 highlights

- **Dead-pixel fix:** nukes now leave the configured count (default 6) instead of blanking the feed.
- **Stronger IR defaults:** higher default silhouette fill and edge glow.
- **Day/Night presets:** capture and apply the full FLIR look; buttons plus rebindable keys.
- **Thermal scan optimization:** lower rebuild rate, LOS raycast budget, longer LOS cache, and rebuild/visible timing diagnostics.
- **HMD-only contour masks:** target and thermal masks render at HMD feed resolution and are composited through the HMD window mask, so contour and heat cannot draw outside the display.
- **Fireball scanlines:** local scanline contrast around the bright fireball scales with zoom.

### 3.2.2 highlights

- **White-hot / black-hot IR:** IR heat now uses the FLIR polarity. No green IR glow, no rings.
- **Feathered silhouette fill:** aircraft, ground vehicles, and ships use a polarity-colored silhouette with a soft edge glow, not a radial halo.
- **Fireball contour:** flares and explosions contour the actual bright fireball core using a luminance threshold.
- **Zoom blur:** the entire FLIR feed blurs as digital zoom pixelates; target markers and HUD stay sharp.
- **Nuke sensor damage:** large explosions warp the FLIR feed and leave dead pixels until the player enters a new aircraft.
- **TESTERS GUIDE updates:** new polarity, fireball, blur, and nuke-effect diagnostics.

### 3.2.1 highlights

- **F1 quick actions:** F1 now contains only **Crosshair Settings**, **Settings**, and **FLIR Mode: ON/OFF**. All other See-Through Airframe entries are hidden from Configuration Manager.
- **Frame Time redesign:** F11 > Performance now shows a labeled frame-time graph with target/spike/average lines, color-coded frames, 10-second vs session spike counts, and subsystem timing bars.
- **IR silhouette fill:** IR-emitting aircraft, ground vehicles, and ships can be filled with the thermal contour color using a new mesh mask. Flares and explosions remain radial glow.
- **FullOverlay only:** SeeThroughCanopy and BehindPanel were removed. FullOverlay is forced for compatibility.
- **Temporary TESTERS GUIDE:** F10 > Guide and the README now include a test checklist, performance-graph explanation, report instructions, and troubleshooting.
- **F1 focus handoff:** opening a quick action closes Configuration Manager and clears its search focus so typing goes to the selected menu.

### 3.2.0 highlights

- **Shared UI kit:** F10 and F11 now use the same theme-aware controls, cards, spacing, and status colors.
- **F10 sidebar navigation:** settings tabs are grouped into Display, World, Input, and System instead of a crowded top grid.
- **F11 Debug Center:** resizable, draggable console with sidebar navigation, Overview, Input/UI, Scene, Performance, IR Glow, Targets, FLIR/AE, Turrets, HUD, Render/RT, Isolation, Logs, and Report tabs.
- **Input/UI diagnostics:** inspect the settings key, raw key state, focused UI object, `InsideInputField`, chat state, cursor, and recent hotkey attempts without opening F10.
- **Performance monitor:** frame time, 1% low, max frame, GC memory/collections, per-subsystem timings, and a spike log with scene/FLIR/IR context.
- **Render/RT diagnostics:** FLIR, contour, meter, and feed-display sizes, adaptive scale, shader state, and isolation counts.
- **Better logs:** text filter, copy, clear, and severity coloring.
- **Report schema 2:** adds `Scene`, `Performance`, `InputUI`, and `SchemaVersion` while keeping the existing sections.
- **F8 editor and shared overlays:** next rollout; their behavior is unchanged in this build.

### 3.1.1 highlights

- **Multiplayer F10 fix:** the settings hotkey now opens even when a multiplayer search, lobby, or chat field has focus.
- **Focus cleanup:** opening settings deactivates the selected game input, clears the EventSystem selection, and closes an active chat box.
- **Input diagnostics:** F11 logs and the JSON report now include the configured key, raw key state, `InsideInputField`, selected UI object, chat state, cursor state, scene, and the last hotkey attempt.
- **F11 in multiplayer:** the tester console now opens regardless of game input-field focus, so diagnostics remain available in multiplayer.
- **New plugin GUID:** settings now use `com.yaeger.seethroughairframe.cfg`.

### 3.1.0 highlights

- **Flares now glow reliably:** active `IRFlare` objects are scanned directly, independent of the aircraft’s 100 m IR-source culling.
- **Configurable flare signature:** `Flare Heat` and `Flare Radius` replace the old faint 1/12 aircraft source.
- **Stateful ground firing heat:** sustained fire builds heat; firing heat dissipates after the burst stops.
- **Explosion IR signatures:** active `Shockwave` effects scale heat, radius, and duration with yield.
- **Thermal contour overlay:** configurable isotherm bands/color/opacity/thickness around aircraft, ground, ship, flare, and explosion signatures.
- **Effect diagnostics:** F11 and JSON now include Effect/Flare/Explosion sources and counts.

### 3.0.0 highlights

- **Visual IR Glow:** aircraft, ground vehicles, and ships show thermal hot spots and soft body glow in the FLIR feed.
- **Aircraft use real IR data:** `IRSource` engine/nozzle intensity and flares feed the glow directly.
- **Ground/ship synthetic heat:** speed, throttle, recent firing, and burning add heat on the same 0–12 scale as the cockpit IR gauge.
- **Buildings are excluded:** they never generate thermal sources.
- **Engine, body, flare, and muzzle sources** with terrain/building line-of-sight occlusion.
- **New F10 IR Glow tab** for intensity, color, radius, softness, class toggles, synthetic heat, and performance limits.
- **F11 IR tab and JSON `Thermal[]` diagnostics** list visible sources, intensities, distances, screen positions, and selection state.
- **Visual-only:** no changes to IR missile seekers, AI targeting, or gameplay signatures.

### 2.1.3 highlights

- **Firing-cone azimuth fix:** non-full firing-cone envelopes no longer report a +180° shifted arc. RAH72 limits now match the turret instead of pinning the PlanView marker at the wrong edge.
- **Correct limit source:** full/unlimited firing cones fall back to the mechanical traverse and elevation limits, fixing AH31 Kukri and Aryx PropAttacker gimbal displays.
- **Manual-vector command path:** PlanView uses the game's manual turret vector for the commanded marker and limit evaluation, not camera forward.
- **LIMITS semantics:** **LIMITS** now appears only when the command is moving but the gun has stalled at a known limit. **COINCIDENCE** remains the unexpected aim-mismatch label.
- **PNG tab:** F8 editor now has separate **Shapes**, **Contour**, **PNG**, and **Presets** tabs.
- **Turret report fields:** JSON self-test reports now include the full PlanView diagnostics (commanded aim, display ranges, raw limits, aim error, speeds, labels, and limit source).

### 2.1.2 highlights

- **Turret aim diagnostics:** PlanView now shows **COINCIDENCE** for unexpected aim mismatch and **LIMITS** only when the gun stalls at a known limit. Both hide when aligned. Uses the game's manual turret vector.
- **Custom turret discovery:** falls back to all `Turret` components on the local aircraft, so AH31 Kukri nose mounts and Aryx 30MM Swivel cannon limits can be read.
- **Expanded startup effects:** Scanline, Iris, Wipe, Glitch, CRT, Blinds, and Static, with shared direction/softness/line/beam/glitch controls and wider duration, delay, pixel scale, and flicker-rate limits.
- **New startup curves:** EaseInOut, Bounce, and Elastic.
- **Replay Startup Now** button in F10 > Startup.
- **New crosshair shapes:** Horseshoe, Post, Dashed Circle, Dashed Box, X-Cross, Double Chevron, Caret, and Quadrant, plus a Dash Count control.
- **Adaptive resolution default is 50 FPS** (migrates old 90 FPS defaults).

### 2.1.1 highlights

- **Reset All Settings to Defaults** in F10 > General. It preserves keyboard shortcuts, HOTAS bindings, F10/F8 window layout, and crosshair preset files.
- **Apply Performance Profile** in F10 > General.
- **Adaptive Resolution** targets 50 FPS by default while keeping the manual resolution scale as the upper bound. Disable it for a fixed manual scale.
- **PlanView** now draws the real turret limit envelope, actual and commanded aim, and a **LIMITS** warning. F11 > Plan View can capture raw/computed limits and export a self-test report.
- **PixelStart** now starts fully opaque and resolves from coarse pixel blocks to full resolution. **FadeAndPixel** adds the opacity fade.
- **Color presets** are shortened to Custom, Green, Blue, Orange, White, and Red. Legacy palettes remain under **More presets**.
- FLIR camera post-processing is disabled in 2.1.1, reducing GPU cost and removing unintended bloom/DoF in the thermal feed.
- The contour mask can render at a lower resolution and uses an R8 mask format.

---

## Installation

1. Install BepInEx 5.4.x for Nuclear Option.
2. Install BepInEx Configuration Manager if it is not already present.
3. Copy this package's `BepInEx` folder into the Nuclear Option game folder.

```text
Nuclear Option/
  BepInEx/
    plugins/
      SeeThroughAirframe/
        SeeThroughAirframe.dll
        seethroughairframe.bundle
        gimbal-font-atlas.png
        FONT-LICENSE.txt
```

4. Start the game, enter cockpit view, and press **F9** to cycle Off / FLIR / CCTV / Light Amp.
5. Press **F10** for the complete settings UI.
6. Press **F1** for quick actions: Crosshair Settings, Settings, and Vision Mode.

> This build uses the `com.yaeger.seethroughairframe` plugin GUID. Settings live in `BepInEx/config/com.yaeger.seethroughairframe.cfg`. Settings from older builds are not loaded automatically; copy matching values from the previous config file if you want to keep them.

---

## Vulkan package (4.9.8)

A separate Vulkan build is available for systems where Nuclear Option runs on Vulkan.

- **DX11 line:** 4.9.8
- **Vulkan line:** 4.9.8 Vulkan
- **Feature parity:** the Vulkan package includes all 4.9.8 features, including the two-channel WHOT/BHOT silhouette fill and rim, fire sources for ground fires and burning units, exhaust heat-haze and afterburner flame sources, fire/haze scanline shimmer, 10 km full-strength / 15 km thermal signatures, real IRSource/engine/afterburner strength scaling, the opaque sensor feed, flare heat shimmer, AR Canopy, the BHOT auto-exposure sky fix, adaptive feed throttle, incremental thermal rebuild, 10 km map-contact auto-acquire, top-down ODS range scope, full TD Designator, contour-first selected target, targeting pod, fixed pod panel/HUD, cockpit FOV restore, manual 40x zoom, target cycling, F11 TGP Master Tester, night-vision passthrough, pod HUD styling/placement, and the startup effects.
- **AR Canopy on Vulkan:** `AR Canopy Full-Resolution Feed` defaults off on Vulkan so the performance profile is preserved; the feed still fills the canopy using the configured HMD feed resolution. Enable full-resolution in F10 if you have GPU headroom.
- Install only one package. Both use `BepInEx/plugins/SeeThroughAirframe`.
- **Heavy performance profile on first launch:** Low clarity, 1280x736 feed, 0.4 standard / 0.65 pod resolution, adaptive 60 FPS with a 0.35 floor, 30 Hz feed updates, noise/scanlines/digital blur off, 8 Hz target outlines, 3 Hz contours, 12 target / 8 contour caps, 6 IR sources at 4 Hz, silhouette fill off, and instant startup.
- **Vulkan feed throttle:** the FLIR camera renders at 30 Hz by default and reuses the last frame between updates to cut the second-scene render cost. Adaptive Feed Rate can lower it to 15 Hz under load. Change it under **F10 > FLIR > Feed Update Rate / Adaptive Feed Rate**.
- Target contours and IR silhouette fill are off by default for performance. Enable them in F10 if you have GPU headroom.
- The profile writes the shared DX11/Vulkan config. Switching back to DX11 keeps the last values; use F10 or Reset All Settings to retune.
- To launch with Vulkan in Steam: right-click **Nuclear Option** > **Properties** > **General** > **Launch Options** and add:

  ```text
  -force-vulkan
  ```

  Remove the option to return to Direct3D 11. Use `-force-d3d11` to force the DX11 path.
- If the feed is missing or the log reports `not supported`, verify that the installed package matches the game's graphics API.

---

## Controls

| Key | Action |
| --- | --- |
| **F10** | Open/close the See-Through Airframe settings window |
| **F9** | Cycle Off / FLIR / CCTV / Light Amp |
| **CCTV Mode Key** | Direct CCTV switch; unbound by default |
| **Light Amp Mode Key** | Direct Light Amp switch; unbound by default |
| **=** | Hold to zoom in; also pod zoom in while the targeting pod is active |
| **-** | Hold to zoom out; also pod zoom out while the targeting pod is active |
| **Home** | Reset zoom to 1x; resets pod FOV while the targeting pod is active |
| **P** | Toggle the targeting pod |
| **O** | Cycle pod INFORMATION / DECLUTTER |
| **U** | Cycle the pod primary selected target |
| **I** | Cycle Pod HUD Lines: Essential / All / None |
| **Y** | Reset pod FOV and re-lock the newest selected target |
| **F8** | Open/close the crosshair and contour editor |
| **F7** | Reload the configured PNG marker |
| **F6** | Reset managed colors to default green |
| **F1** | Quick actions: Crosshair Settings, Settings, Vision Mode |

Keyboard shortcuts and HOTAS bindings are additive. HOTAS bindings can use raw buttons, 8-way hats, and directional pads. Analog axes are not captured.

---

## F10 settings window

F10 is the primary UI. It is tabbed, searchable, resizable, and remembers its position and size. Each tab is split into collapsible subsections with a short description, setting count, changed count, per-subsection reset, Modified Only filter, Expand All / Collapse All, and search breadcrumbs. The first subsection on each tab starts expanded.

Tabs:

- **General** - mode, keys, notification, fade timing, reset, performance profile
- **FLIR** - sensor tone, single-target auto exposure, metering region, quality presets
- **Startup** - transition curve, timing, pixel grid, flicker, menu animations, per-aircraft overrides
- **Colors** - color preset, individual colors, UI theme
- **HMD** - opacity, angular projection, native resolution, frame, cockpit overlay, weapons
- **Targets** - marking mode, category filters, line of sight, markers, scaling, contour mask resolution, ranges
- **IR Glow** - aircraft/ground/ship/flare/explosion thermal glow, firing heat, contours, color, size, occlusion, performance limits
- **Turret** - gimbal gauges, plan view, limits warning, aircraft dropdown
- **Targeting Pod** - pod keys, 30% panel placement/size, manual 40x zoom, night vision/FOV lock, HUD lines/font/boxes, target list, group toggles
- **Zoom** - speed, curve, presets, independent FOV, standard clarity, pixelation, adaptive resolution, zoom HUD
- **Controls** - keyboard shortcuts, raw HOTAS capture, detected-device list, last input, conflicts, and clipboard diagnostics
- **Editor** - crosshair/contour editor shortcut and PNG reload
- **Advanced** - diagnostics, master tester console, JSON export, performance stats, F1 quick-action help
- **Guide** - detailed explanation of every feature

The color preset is in **F10 > Colors**. It recolors the FLIR scene, HMD frame, target markers, contours, gimbal, zoom HUD, and the F10 UI theme. CCTV and Light Amp feeds ignore color presets; their HUD elements still follow them. Manual color changes switch the preset to Custom.

Primary presets: **Custom, Green, Blue, Orange, White, Red**. Legacy palettes are available under **More presets**: Cyan, Amber, Magenta, Violet, Lime, Ice, Gold, Teal, Rose, Monochrome.

### Hover tooltips
Hovering a config row or supported control shows a follow-cursor explanation after a configurable delay. Tooltips show the feature name, description, current value, default, range/options, and button actions. Delay, offset, width, font size, and opacity are configurable under Hover Tooltip.

### F1 behavior

F1 opens a compact quick-action menu with exactly three entries:

- **Crosshair Settings** - opens the F8 editor.
- **Settings** - opens the full F10 window.
- **Vision Mode** - cycles Off, FLIR, CCTV, and Light Amp and shows the current mode.

All other See-Through Airframe config entries are hidden from Configuration Manager. Configuration Manager's own global controls and other plugins are unchanged. F1 cannot be restyled by this mod without patching Configuration Manager itself; the themed UI is F10.

---

## Vision modes

- **Off** disables the feed.
- **FLIR** uses the thermal/tone pipeline described below.
- **CCTV** is a full-color normal camera passthrough with the actual game skybox. It keeps the normal scene colors, applies CCTV exposure/brightness/contrast/gamma/black level, and adds scanlines and sensor noise. IR heat, thermal silhouettes, fireballs, and target contour masks are disabled.
- **Light Amp** is a full-color amplified camera mode with the actual game skybox, bright-pass bloom, scanlines, and automatic gain/gamma/brightness tuning. The auto-tune interval defaults to **1 second** and is configurable. Tuning is runtime-only and independent from FLIR auto exposure. `Light Amp Color` is an optional tint, default white.
- CCTV and Light Amp feeds are not affected by color presets. The HMD frame, target markers, turret overlay, and zoom HUD still follow the active color preset.
- All active modes keep the HMD frame, zoom HUD, target markers, and turret overlay. CCTV and Light Amp skip the expensive thermal and contour mask renderers.
- **F9** cycles Off → FLIR → CCTV → Light Amp → Off. **CCTV Mode Key** and **Light Amp Mode Key** under Controls switch directly and default to unbound.
- F10 has a dedicated **Vision** tab for mode selection, CCTV tone, and Light Amp auto exposure.

### CCTV settings

- **CCTV Exposure / Brightness / Contrast / Gamma / Black Level** shape the full-color camera image.
- **CCTV Scanlines / Noise** add the CCTV sensor look.
- **CCTV Tint / Intensity** control the final color and strength. White tint keeps normal camera colors.
- CCTV renders the game skybox; color presets do not tint the feed.

### Light Amp settings

- **Light Amp Update Interval** — default 1.0 s.
- **Light Amp Brightness Target** — final brightness the auto-tune aims for.
- **Light Amp Min/Max Gain** and **Gamma Min/Max** bound the automatic adjustments.
- **Light Amp Contrast / Bloom / Scanlines / Noise / Black Level / Intensity / Color** control the full-color amplified look. Color is an optional tint; white keeps the original scene colors.
- Light Amp renders the game skybox; color presets do not tint the feed.

---

## FLIR

- **Enable Vision Feed** is the master feed switch for FLIR, CCTV, and Light Amp.
- **FLIR Polarity** - White Hot or Black Hot.
- **FLIR Intensity** scales the palette.
- **FLIR Gain / Contrast / Brightness / Gamma / Black Level** shape the luminance response.
- **FLIR Noise / Scanlines** add sensor character. **Noise Reduction** adds spatial smoothing.
- **Auto Exposure** meters the actual FLIR feed and targets **final displayed brightness** after tone and polarity. Day/Night presets capture and apply complete FLIR looks; testers can tune and capture their own defaults.
- **Auto Exposure Brightness Target** sets the final signal brightness the AE loop aims for. Higher is brighter; lower protects highlights.
- **Auto Exposure Metering Region** - Full Frame, Center 50%, or Spot 25%. The active region is outlined in the debug view.
- **Sky-independent Auto Exposure:** feed metering identifies sky from near-black raw feed RGB and excludes it entirely. When the metering region contains only sky, the AE loop holds the last scene exposure instead of moving EV.
- **Auto Exposure Sky Rejection** is a legacy config key; it is retained only for compatibility and no longer affects metering.
- **Hot Effects** draws afterburners, heat haze, smoke, contrails, air-wake particles, and KROP effects as a soft HMD-only thermal mask. They render white in White Hot and black in Black Hot, fade from 9 km, and are hidden beyond 10 km. `Effect Fade Out` controls the post-emission tail.
- **Auto Exposure Metering** - Feed uses the actual render texture; Ambient is a fallback lighting estimate.
- **Auto Exposure Speed / Deadband / Update Rate** control the adaptive response. There are no user exposure limits; only a very wide internal safety clamp.
- **Auto Exposure Gain** is a manual multiplier applied **after** auto exposure. **Exposure Compensation** is a manual EV trim applied after auto exposure. Both work with auto exposure on or off and are ignored by the AE loop.
- **Auto Exposure Debug** shows the meter thumbnail, region outline, raw and final brightness, sky mask fraction, scene/effect sample counts, sky-hold state, EV clamp state, polarity, EV, manual gain, and final exposure.
- FLIR Gain/Contrast/Brightness/Gamma shape the tone curve. Because AE targets final brightness, it will partly compensate average brightness changes from those controls while it is enabled. Use Auto Exposure Gain as the post-AE brightness trim.

### Day/Night presets

F10 > FLIR has **Apply Day**, **Apply Night**, **Capture Day**, **Capture Night**, and **Reset Day/Night Defaults**. The shipped Day and Night snapshots are the factory defaults; **Reset Day/Night Defaults** restores them without touching saved preset names. A preset captures the full FLIR look: auto exposure, brightness target, metering, exposure compensation, gains, tone, black level, noise, scanlines, HMD opacity, polarity, and FLIR color. Testers tune the feed, click Capture, and their Day/Night defaults persist. The **Preset Day Key** and **Preset Night Key** are in Controls and default to unbound.

The FLIR feed is a second scene render. It is inherently more expensive than FLIR off.

---

## Startup

- **Startup Effect** - Fade, PixelStart, FadeAndPixel, Flicker, Scanline, Iris, Wipe, Glitch, CRT, Blinds, Static, RadialSweep, Hologram, FlickerPixel, BlindsStatic, ScanlinePixel, or Instant. New installs default to **FadeAndPixel** (Fade + PixelStart). PixelStart starts fully opaque with coarse pixel blocks and resolves to full resolution; FadeAndPixel adds the opacity fade. Scanline/Wipe/Iris/Glitch/CRT/Blinds/Static/RadialSweep/Hologram are shape-based reveals with configurable direction, softness, line/beam, glitch, band, and iris-center controls. FlickerPixel combines flicker with the pixel grid, BlindsStatic combines blinds with static noise, and ScanlinePixel combines the scanline reveal with the pixel grid. MosaicDissolve, SpiralReveal, ScanSweep, and BlockWipe were removed and migrate to the new effects.
- **Startup Duration / Delay** - timing; expanded to 0.1–10s duration and 0–10s delay.
- **Startup Curve** - Linear, Smooth, EaseIn, EaseOut, Exponential, EaseInOut, Bounce, or Elastic.
- **Startup Pixel Scale / Pixel Softness** - initial digital grid and softness. Lower Pixel Scale values start with larger blocks.
- **Replay Startup Now** - previews the selected effect on the active feed without restarting.
- **Opacity Fade / Minimum Opacity** - alpha blending.
- **Flicker Intensity / Rate** - flicker blend.
- **Replay Mode** - every FLIR entry or first entry per aircraft.
- **Startup State** - Restore Last, Always Off, or Always FLIR at load.

Per-aircraft startup overrides use the loaded aircraft dropdown and override effect, duration, pixel scale, and curve.

### Menu animations
F10 and F8 can animate separately:

- Instant, Fade, FadeAndPixel, Slide, Scale, or Flicker.
- Open/close duration and delay.
- Curve, fade start opacity, slide distance/direction, scale start.
- Pixel block size and Random/Scanline/Radial reveal pattern.
- Flicker intensity/rate.
- Independent F10 and F8 enable toggles.
- Menus default to Fade; feed defaults to Fade + PixelStart.
- Input is disabled until opening finishes; closing keeps the window visible until the animation ends.


---

## HMD frame and window

- **HMD Opacity** fades the entire head-mounted display: feed, frame, target markers, contour, gimbal, and zoom HUD. Lowering it lets the cockpit and MFDs show through.
- Frame color, brightness, glow, opacity, border width, glow width, shadow width, and shadow opacity.
- **HMD Horizontal FOV** and **HMD Vertical FOV** define the angular size of the projected image on the visor. **Lock HMD Aspect** keeps them matched to the native image aspect; unlock only for an intentional stretched projection.
- **Window Width Pixels** and **Window Height Pixels** are the HMD's native render resolution. They control sharpness, not projected size. **Window Offset X/Y Pixels** are native projection offsets that scale with the HMD.
- Vanilla FOV is the pilot's view FOV. It determines how much of the fixed HMD projection is visible:
  - At 90° vanilla FOV, a 90° HMD fills the view.
  - A narrower vanilla FOV magnifies and crops the HMD; when it exceeds the screen, only the central portion is visible.
  - The HMD image is never resized to fit. The frame edges go offscreen when the projection overflows.
- The FLIR sensor's 1x FOV matches the HMD FOV, so the visible image stays 1:1 with the world at 1x. FLIR zoom magnifies the image inside the HMD; vanilla zoom only changes the visible crop.
- The HMD keeps its native resolution, so extreme vanilla zoom magnifies its pixels. Increase the native resolution if you want a sharper crop.
- The HMD projection is migrated from the old pixel window once, preserving the old on-screen look at the default FOV.
- Corner radius and edge feather remain window-relative.
- **Cockpit Overlay** is fixed to **FullOverlay**. The old **Behind Panel** and **See-Through Canopy** modes were removed; older config values are migrated to FullOverlay.
- **Feed Plane Distance** controls the cockpit feed plane.
- **Hide Own Weapons In Cockpit** hides the local aircraft's weapons, stores, and pylons while FLIR is active.

---

## Targeting pod

The targeting pod is a separate display placed in a configurable screen corner. The game HUD is always left fully visible; the pod cleans only its own HUD lines.

- **Toggle Pod:** **P** by default. The normal HMD is replaced while the pod is active and restored on exit.
- **Cycle Submode:** **O** by default. `INFORMATION` shows the full symbology; `DECLUTTER` shows only the LOS reticle, target overlay, optional target markers, and the INFO/DECL label. The F10 **Default Submode** dropdown also forces the live mode while the pod is active, and F11 > Pod has force buttons.
- **Pod HUD Lines:** **I** cycles Essential, All, and None. None hides non-target pod lines but keeps the TD cursor and target symbology visible. **Y** resets the pod FOV and re-locks the newest selected target.
- **Placement:** `Pod HMD Placement` selects Top Left, Top Right, Bottom Left, Bottom Right, or Center. Default is **Bottom Right**, **30% screen height**, width capped at 34% of the screen, with a 2% margin. F11 has 25/30/35/40% size presets.
- **Target tracking:** the pod locks one primary target and keeps it until **U** or the F11 button explicitly cycles it. It aims at the unit centre of mass, applies zero lead to ground targets, and shows the full selected-target list. This prevents target drift and unintended target switching. A target change gets a temporary 720°/s acquisition boost that bypasses slew smoothing, and the normal slew cap is 240°/s.
- **Auto acquire:** when the game target list is empty, the pod can acquire a revealed enemy near its line of sight within **Auto Acquire Range** (default **10 km**). The map-contact filter is on by default, so unrevealed enemies are skipped. This is pod-only and never changes the game weapon target list. Press **U** to turn it into a manual pod lock.
- **TD rendering:** the selected/locked target uses the FLIR contour only. Other visible enemies in TGP mode use the full TD Designator cursor. An off-panel selected target keeps an edge locator, and a dim LOS cursor appears when no target is locked. If the selected-target contour is disabled, a compact Designator fallback appears.
- **Target loss:** the pod holds the last line of sight. `TRACK LOST` is shown until a new primary is selected.
- **Manual zoom:** Auto Zoom was removed. While the pod is active, hold the normal Zoom In / Zoom Out keys (**=** / **-**) to change pod FOV and press **Home** to reset. Pod zoom uses the normal HMD Speed, Acceleration, Curve, and Smoothing controls. It ranges from **1x to 40x** by default and ignores Optical Pod Aircraft Tokens.
- **Night vision:** `Keep Game Night Vision In TGP` keeps normal in-game NV usable while the pod is active.
- **Cockpit FOV:** `Lock Cockpit FOV In TGP` is off by default. Enable it only to freeze the cockpit/HMD FOV while the pod is active; the original FOV values are restored on exit.
- **Panel/HUD lock:** the pod panel and HUD use one fixed screen-space rectangle. Text, boxes, reticles, and target cues are clipped to it and do not move or resize with zoom.
- **Slew limits:** removed entirely. The pod tracks without azimuth/elevation clamping, limit warnings, or F11 limit plots.
- **Large display:** pod feed native resolution is independent of the normal HMD. Defaults are 1920×1080.
- **Pod HUD styling:** Smooth or Pixelated font, Off/Text/Group Panels boxes (default **Text**), box borders, text shadow, box color/opacity/padding, line thickness, and line opacity. Text and Box colors can be set manually or with Green/Amber/White/Cyan/Blue/Red presets.
- **TD/Contour:** `Pod Contour Scope` defaults to **SelectedTarget**, so the locked target is marked by its FLIR contour. `Pod TD/Contour Range` defaults to **40,000 m** and is adjustable. `TD Overlay FLIR Contour` can be disabled.
- **TD Designator:** the secondary-target cursor offers Designator, Diamond, Circle, Bracket, Chevron, Crosshair, and **Marker** styles. Designator includes a gate, corner brackets, crosshair, center dot, lock state, and optional range/bearing/class text. F8 > **TGP TD** has a live preview and controls for gate size, corner length, gap, line thickness, dot size, opacity, secondary scale, and element toggles.
- **Gimbal isolation:** all mod turret/gimbal overlays are forced off while the pod is active, and the game turret HUD is hidden and restored on exit. The rest of the game HUD remains visible.
- **DECLUTTER:** no text blocks or flight scales; the INFO/DECL label and optional FOV readout remain.
- **Navigation:** Nuclear Option has no player flight plan. STPT uses the selected target; WPT uses the nearest active mission objective, falling back to a map waypoint.
- **Laser and LANTIRN labels are derived** from available game state. Nuclear Option does not expose native LANTIRN modes or a laser code, so the code is a configurable pod display value.
- **A-G delivery is range/time only** in this release: RNG, SRNG, TOF, TTR, TTI, LAR, and IN RNG.

Pod settings live in F10 > Targeting Pod. F11 > Pod is the **TGP Master Tester**: pod line isolation and line test, all selected targets with primary cycling, camera/zoom diagnostics, forced INFORMATION/DECLUTTER, placement and size presets, night-vision state, and diagnostics.

## Onboard Defense System

The ODS is an optional sidecar panel attached to the **left edge of the active HMD display**, top-aligned. It follows the HMD window and attaches to the targeting pod panel when the TGP is active. It is **OFF by default** and hides when the HMD/FLIR feed is off.

- **Top-down range scope:** default **10 km across**. The outer ring is 5 km from the aircraft and the inner ring is 2.5 km. Missiles move inward as they approach; beyond-range contacts clamp to the outer ring with an inbound chevron.
- **Fixed compass rose:** `0` at the top, labels every 30°, ticks every 5°, and a blue box showing the aircraft's current absolute heading.
- **Own ship:** a small center symbol rotates to the current heading.
- **Missile markers:** red markers and center-to-marker lines. Missiles only; radar emitters and radar locks are not included in this version.
- **Alert state:** ring, labels, and heading turn **red** during a missile warning, with optional flash. The red alert overrides any preset.
- **Preset follow:** `ODS Color Follows Pod HUD` uses the active Pod HUD Color Preset for the ring and labels. Disable it to use `ODS Ring Color` manually.
- **Minimal text:** no WPT/S/T block, NAV ERROR, ODS STBY, EXCL, ATTACK, MENU, RESET, or ON labels. No flare count because the game already displays it.
- **Panel shape:** about 26% of the display width and 52% of its height by default, with rounded corners and a smooth bottom-right transition into the HMD. `ODS Side` supports Left, Right, and Auto.
- **Configuration:** F10 > Onboard Defense controls side, width, height, overlap, range, corner radius, opacity, idle dim, background opacity, line thickness, font scale, ODS label, heading box, ring labels, missile lines, own ship, range labels, max contacts, alert flash, ring color, heading color, missile color, and alert color.
- **Diagnostics:** F11 > HUD reports ODS enabled/visible/alert state, display source, contact count, heading, range, nearest contact range, panel rect, and draw time.

---

## Targets and contour

Target outlines:

- **Target Marking Mode**:
  - **All Enemy Categories** - every enabled hostile category.
  - **Enemy Aircraft/Ground/Ships** - excludes buildings.
  - **Explicit Targets Only** - only the aircraft's target list.
- **Enemy Aircraft**, **Enemy Ground Vehicles**, **Enemy Ships**, and **Enemy Buildings** enable individual hostile categories.
- **Neutral / Unfactioned** and **Unknown / Missiles** are off by default.
- **Require Line Of Sight** hides markers for targets blocked by terrain or objects. **Viewport Margin** expands the edge test around the feed.
- Last-known targets, max range, max count.
- Marker style, border width, gap, arm length, rotation, size, marker opacity, and last-known opacity.

Contour settings and **Target Outline Style** live in the **F8 crosshair editor**, on its **Contour** tab:

- FLIR contour scope: Off, TargetList, AllKnown, SelectedTarget.
- CCTV / Light Amp contour scope: same options; factory default is **AllKnown**.
- Contour color, thickness, opacity, smoothing, mask Y flip.
- Keep Previous Contours and Max Contour Targets.
- Target Outline Style including the true mesh silhouette.

The contour mask has its own update rate and retains locked-target history. It clears on destruction or after the target list has been empty for a short grace period.

---

## IR glow

F10 > **IR Glow** adds a visual thermal overlay to the FLIR feed:

- **Aircraft** use their real `IRSource` engine/nozzle intensity.
- **Flares** are scanned directly from active `IRFlare` objects, so they stay visible after moving beyond the aircraft’s 100 m source-culling radius. Use **Flare Heat** and **Flare Radius** to tune them.
- **Ground vehicles** use synthetic heat from speed plus a stateful firing accumulator. Sustained fire builds heat; it dissipates after firing stops.
- **Ships** use synthetic heat from throttle, speed, recent firing, and burning.
- **Explosions** are scanned from active `Shockwave` effects. Heat, radius, and duration scale with yield, giving large explosions a much larger and longer-lived signature.
- **Buildings are intentionally excluded** and never generate thermal sources, even when burning.
- Engine, body, flare, muzzle, and explosion sources are projected into the feed and checked against terrain/buildings for line of sight. Units use a feathered silhouette; flares/explosions use a luminance-based fireball contour.
- Engine glow follows the same **0-12 IR scale** as the cockpit IR gauge.
- **Thermal Contours** and the old colored IR glow were removed. Unit heat is a polarity-colored feathered silhouette; flares/explosions contour the bright fireball core. The color is white in White Hot and black in Black Hot.
- **Silhouette Fill** uses a second mesh mask to fill IR-emitting aircraft, ground vehicles, and ships with the polarity heat color. The edge is feathered with an optional soft edge glow. Flares and explosions use a luminance-based fireball contour. Target Contour remains a separate outline system.

Settings include master enable, intensity, radius scale, softness, max sources, max range, update rate, line-of-sight, per-class toggles, body glow strengths, ground/ship brightness, synthetic heat values, flare heat/radius, firing heat build/cool rates, muzzle heat, burning heat, explosion heat/radius/duration, silhouette fill opacity, silhouette feather/edge glow, and fireball threshold/feather.

This is **visual-only**: it does not register IR sources with the game, does not change IR missile seekers, and does not alter AI targeting.

The F11 **IR** tab shows live source counts and the source list. JSON reports include a `Thermal[]` array with unit/effect, class, kind, intensity, distance, screen position, radius, occlusion, and selection state.

---

## Sensor effects

Large explosions trigger vision-feed sensor damage in FLIR, CCTV, and Light Amp:

- **Nuke Effects** enables distortion and dead pixels.
- **Nuke Yield Threshold** is the minimum `Shockwave` yield in kilotons. Default is 1.5 kt.
- **Distortion Strength / Duration / Frequency** control the wobble. Defaults are 0.012 strength, 10 s duration, and 15 Hz.
- **Distortion Pixel Size** controls the pixel block size. Default is 8 feed pixels.
- **Dead Pixels** leaves fixed sensor pixels on the AR Canopy glass or HMD/TGP display after a large explosion. Damage persists until a new aircraft or Clear Sensor Damage.
- **Dead Pixel Count / Style / Size / Color** control the pattern. Default is 120 pixels in Block style, with a 4 screen-pixel block size.
- **Dead Pixel Style** provides Block (solid square), Speckle (single scattered pixels), and Cross (plus-shaped clusters with a minimum 3x3 footprint).
- **Canopy attachment:** AR Canopy dead pixels are sampled on the canopy glass meshes and move with the glass. HMD/TGP dead pixels stay inside their display windows.
- **Cockpit masking:** canopy decals are depth-tested, so the dashboard, seat, stick, and canopy frame occlude them.
- **Explosion Scanline Strength / Frequency** under IR Glow control the scanline contrast around the bright fireball. Strength defaults to 0.7 and applies a base effect at 1x; zoom increases it.
- **Reset Nuke Defaults** in F10 > FLIR restores the shipped nuke sensor preset.
- **Clear Sensor Damage** in F11 > Render/RT clears the fading damage manually.
- Target markers, turret overlays, and HUD stay stable; only the active vision feed is affected.

---

## Crosshair editor

Press **F8**. The editor has **Marker**, **Contour**, and **Presets** tabs.

Procedural shapes:

- Basic: Circle, Box, Square, Rectangle, Rounded Box, Diamond, Dot, Line.
- Targeting: Cross, Chevron, Corner Brackets, Bracket, Target Box, Mil-Dot.
- Technical: Triangle, Hexagon, Octagon, Ring, Double Ring, Arc, Star, Contour.
- Additional: Horseshoe, Post, Dashed Circle, Dashed Box, X-Cross, Double Chevron, Caret, Quadrant.
- Cross Ticks has been removed; older presets are remapped to Cross.
- Custom: PNG layers and full PNG marker import.

Per-shape controls:

- Width and Height (independent horizontal/vertical extents).
- Border Width.
- Corner Radius for box shapes.
- Gap only for shapes that use it: Cross, Chevron, Corner Brackets, Bracket, Mil-Dot, Horseshoe, Double Chevron, Quadrant.
- Dash Count only for Dashed Circle and Dashed Box.
- Offset X/Y, Rotation, and Color.
- Every field has a Reset button; **Reset Shape Settings** restores the whole shape.
- Legacy presets without Width/Height fall back to Size, preserving their appearance.

PNG markers:

- **Use PNG As Marker** imports a single full-color PNG marker; **Add PNG Layer** composites a PNG into the current preset.
- PNG colors are preserved by default. Enable **Tint with target color** to colorize the composed marker.
- Import, layers, tint, and Apply all live on the **Marker** tab, so no menu hopping is required.

Target scaling:

- Preset-level **Target Scale** multiplier.
- **Target Scale Mode**: World Size, Screen Size, or Hybrid.
- Configurable target minimum/maximum screen fraction and fixed screen size.
- Custom marker aspect is derived from the composed shape bounds so wide markers are not padded inside a square box.

Contour settings and the Target Outline Style selector live on the **Contour** tab; the target contour overlay, FLIR scope, and CCTV/Light Amp scope can also be toggled and reset there. CCTV and Light Amp default to **AllKnown**; FLIR defaults to **SelectedTarget**. Presets can be saved, loaded, deleted, or exported. The editor remembers its window position and size between sessions. PNG files live under `BepInEx/plugins/SeeThroughAirframe/Crosshairs`.

---

## Turret gimbal

- Enable/disable gimbal display.
- Comma-separated aircraft tokens; empty allows every turret-equipped aircraft.
- **Add Turret Gimbal Aircraft** appends a loaded or modded aircraft token.
- Show door gunners.
- **Gimbal Display Style**:
  - **Gauges** - the existing azimuth/elevation gauges (default).
  - **Plan View** - a compact azimuth/elevation plot with the real limit envelope, actual aim, commanded aim, and an in-box **LIMITS** warning when the gun stalls at a limit. **COINCIDENCE** appears in amber when the actual gun direction does not match the game's manual turret vector and the gun is not at a known limit; both labels hide when aligned. Optional labels and forward tick.
  - **Both** - draw both styles.
- Plan-view corner, size, margin, opacity, background opacity, and labels.
- Full-traverse azimuth is centered: 0 degrees forward at the center, +/-180 degrees at the edges.
- Optional 0° forward tick and full turret names (`NOSE`, `VENTRAL`, `DOOR L/R`).
- Plan-view labels are separated from the marker plot area to prevent overlap.
- Box size, margins, opacity, line thickness, marker size, text height, background opacity.
- Labels, angles, limits, limit ticks, gauge fill.
- Dual gunner layout for the Ibis and similar stations.
- LIMITS warning with color, position, offsets, flash, rate, text size, and threshold.

The LIMITS warning stays red for safety by default.

---

## Zoom

- Standard and optical-pod max zoom.
- **Link FLIR FOV To Cockpit FOV** is off by default, so manual cockpit FOV changes do not alter the FLIR sensor FOV. Enable it to make the sensor follow the cockpit. **FLIR Base FOV** sets an independent sensor base FOV when linking is off; 0 uses the HMD vertical FOV.
- Optical Pod Aircraft Tokens and aircraft dropdown.
- Zoom Speed, Acceleration, Curve, and Smoothing.
- **Standard Clarity** presets (Low, Medium, High, Ultra) set the standard-aircraft resolution scale, filtering, and pixelation together. High is the default: a clearer image with digital pixelation starting at 3x.
- Digital zoom pixelation, pixelation start zoom, max-zoom pixel scale, and **Digital Zoom Blur**. The entire FLIR feed softens as pixelation increases; target markers and HUD remain sharp.
- Standard and pod resolution scales.
- Per-aircraft zoom overrides for max zoom, resolution, filter, pixelation, max pixel scale, pixelation start, and curve.

Zoom HUD:

- Off/on.
- Nine-point placement: four corners, four edges, and center.
- Offset, size, font size, and opacity.
- Format: multiplier, FOV, or both.
- Style: Text, CompactScale, or FullScale.
- Background, fade, fade delay, and show-only-while-zooming.
- **Avoid Overlap** automatically moves the zoom HUD when it would collide with the turret gauges or plan view.
- **Zoom In** and **Zoom Out** are held; **Zoom Reset** returns to 1x.
- Keyboard and HOTAS bindings are additive.

---

## Controls and HOTAS

The mod polls Rewired directly instead of relying on Unity keyboard input. The F10 **Controls** tab merges keyboard shortcuts and HOTAS bindings into one row per action.

Supported elements:

- Raw buttons
- 8-way hats, including diagonals
- Directional pads

Analog axes are not offered for new captures.

Behavior:

- Toggle actions fire once per press.
- Zoom actions stay held.
- Each binding stores the device GUID/name, element kind, index, and direction.
- If the GUID changes after a reconnect, the hardware name is used as a fallback.
- Capture listens for fifteen seconds.
- A captured element shows Keep, Retry, and Cancel before it is committed.
- Buttons are checked across every device before hats and d-pads, so a noisy gamepad or virtual device cannot steal a HOTAS button bind.
- The Controls tab has a device filter, detected-device list, last raw input, recent inputs, and a Copy Diagnostics button.
- Keyboard shortcuts remain active at the same time.

Bindings are in the F10 **Controls** tab and in the plugin `.cfg` file. The legacy **HOTAS** config section is read for compatibility but is no longer shown as a separate tab.

---

## Tester diagnostics

- **F11** opens the Debug Center, including while a multiplayer search, lobby, or chat field has focus.
- Tabs: Overview, Input/UI, Scene, IR Glow, Targets, Pod, FLIR/AE, Turrets, HUD, Performance, Render/RT, Isolation, Logs, and Report.
- The window is draggable and resizable; its position and size are remembered.
- **Input/UI** shows the settings hotkey, raw key state, focused UI object, `InsideInputField`, chat, cursor, and recent hotkey attempts.
- **Performance** shows a labeled frame-time graph (last ~600 frames), target/spike/average lines, 10-second vs session spike counts, 1% low, max frame, GC state, subsystem timing bars, and a spike log with scene/FLIR/IR context.
- **Render/RT** shows FLIR, contour, thermal mask, meter, and feed-display sizes, adaptive scale, shader state, and isolation counts.
- Buttons: Export JSON Report, Copy Path, Reset FLIR Tone, toggle AE Debug, Clear Trace.
- The Auto Exposure tab shows sky mask fraction, scene/effect samples, sky-hold state, clears the AE trace, toggles AE Debug, and resets the FLIR tone.
- The Turrets tab shows each turret's box, plot, marker rectangle, normalized position, computed limits, raw traverse range, raw elevation limits, raw angles, commanded aim, aim error, command/turret speeds, COINCIDENCE/LIMITS flags, command space, and full-traverse state.
- **Capture Turret Limits + Export JSON** logs the raw and computed values for each turret and exports a self-test report.
- **Export JSON Report** is also available in F10 > Advanced.
- Reports are saved under `BepInEx/plugins/SeeThroughAirframe/Reports`.
- Report schema 2 includes config, HMD geometry, AE state and trace, plan-view geometry, turret limits, target state, IR glow sources, thermal mask state, input/UI state, scene/world state, performance samples, recent mod logs, and the full hotkey diagnostic.

### Temporary TESTERS GUIDE

The in-game **F10 > Guide** tab contains the full temporary tester guide with a **Copy Tester Guide** button. The short version:

- **F1** only contains Crosshair Settings, Settings, and Vision Mode. Use F10 for all other settings.
- **Performance graph:** X is time (oldest left, newest right), Y is frame time. Green ≤16.7 ms, amber 16.7–20 ms, red ≥20 ms. White line = average, red line = 20 ms threshold. Spikes (10 s) is the visible window; Spikes (session) is retained until Reset Stats.
- **F10/F11 do not open:** check F11 > Input/UI, read Last Hotkey Attempt, use Clear Game Input Focus, then try F1 > Settings.
- **No feed:** enter a cockpit, press F9 to select a vision mode, verify the shader bundle next to the DLL, and check `LogOutput.log`.
- **CCTV/Light Amp issues:** check the Vision tab and the direct mode keys. Both should show the game skybox and retain normal scene colors. Light Amp should show a full-color amplified feed and update its gain/gamma/brightness on the configured interval. If the sky is black, report the mode and whether the feed camera skybox rendered.
- **F11 > Pod is the TGP Master Tester:** pod line isolation (Essential/All/None plus per-line toggles), line test grid, all selected targets with primary cycling, camera/zoom/limit plot, forced INFORMATION/DECLUTTER, placement readout, and diagnostics. It never hides the game HUD.
- **IR Glow missing:** check F11 > IR Glow for candidates/visible counts. The 4.3.4 report includes Unit Registry, Loaded Units, and Target List counts; zero candidates usually means the unit registry was empty and the fallback did not find units.
- **Night preset too dark:** auto exposure now clamps the effective target above the FLIR tone floor. F11 > Report shows the raw target, effective target, and tone floor.
- **No IR fill:** enable IR Glow and Silhouette Fill, raise fill opacity, check FLIR polarity, and check F11 > Render/RT for an active thermal mask.
- **Rings still visible:** the old colored contour/glow layer is removed; report if rings remain and include F11 > IR/RT state.
- **No fireball contour:** lower Fireball Luma Threshold and check F11 > IR Glow.
- **Zoom blur:** adjust Digital Zoom Blur under Zoom. HUD/targets should remain sharp.
- **Nuke effects:** lower Nuke Yield Threshold; use F11 > Render/RT > Test Nuke FX. Defaults are 1.5 kt, 10 s, 15 Hz, 120 pixels, 8 px distortion blocks, and Block style. Clear Sensor Damage resets dead pixels; Reset Nuke Defaults restores the shipped preset.
- **Day/Night presets:** factory snapshots load on new installs and **Reset Day/Night Defaults** restores them. Tune the FLIR, then F10 > FLIR > Capture Day or Capture Night for custom looks; apply with buttons or the rebindable Preset Day/Night keys.
- **Thermal performance:** F11 > Performance shows Thermal scan, and F11 > IR diagnostics show scan rebuild/visible/LOS timing.
- **HMD contours:** target and thermal masks follow the HMD feed and are window-masked on composite; verify offset and size in F11 > Render/RT.
- **Explosion scanlines:** Explosion Scanline Strength defaults to 0.7 and applies a base effect at 1x; zoom increases it to full strength. Explosion Scanline Frequency controls line spacing.
- **Dead-pixel style:** use Dead Pixel Style to switch between Block, Speckle, and Cross before or after a test nuke.
- **No target contour:** enable **Selected Target Contour** or set Target Outline Style to Contour, choose the FLIR or CCTV/Light Amp scope, and confirm targets are present. CCTV and Light Amp default to AllKnown; FLIR defaults to SelectedTarget. The overlay is independent of bracket/marker style.
- **F8 Gap/Dash Count missing:** those controls are intentionally hidden for shapes that do not use them. Select Cross/Bracket/Mil-Dot for Gap, or Dashed Circle/Dashed Box for Dash Count. Use Reset to restore a field's default.
- **FPS spikes:** F11 > Performance > Reset Stats, reproduce, then Export JSON from F11 > Report.
- **Reports:** attach the newest `BepInEx/plugins/SeeThroughAirframe/Reports/STA-report-*.json` and `BepInEx/LogOutput.log`.
- **Old settings:** 3.2.x uses `com.yaeger.seethroughairframe.cfg`; copy matching values from the previous config if needed.

---

## Performance

Use **F10 > General > Apply Performance Profile** for a known fast baseline. It sets Medium clarity, a 0.55 base feed scale, adaptive resolution at 50 FPS, no noise/scanlines, 10 Hz target outlines, 5 Hz contours, a 16 target cap, a 0.5 contour mask scale, 8 IR sources, and a 5 Hz IR heat update.

Additional controls:

- **Adaptive Resolution** adjusts the feed resolution between the manual scale and Adaptive Minimum Scale to hold Adaptive Target FPS. Lower the target to your display refresh rate or disable it for a fixed manual scale.
- **Standard Resolution Scale** is the manual upper bound while adaptive resolution is enabled.
- **Target Contour Resolution Scale** lowers the contour mask cost; 0.5 is a good performance setting.
- Lower Contour Mask Update Rate and Target Outline Update Rate.
- Raise Auto Exposure Update Rate to sample the scene less often.
- Reduce Max Contour Targets or use SelectedTarget scope.
- Disable Noise Reduction if GPU-limited.
- Use the Text zoom HUD style instead of FullScale.
- Compare the same mission with FLIR off as a baseline.

2.1.1+ disables URP post-processing on the FLIR camera, so the feed no longer pays for bloom, depth of field, or color grading. The contour mask uses an R8 format and can render at reduced resolution.

Enable **Show Performance Stats** in F10 > Advanced to log average FPS, frame time, FLIR camera renders, contour/outline rates, zoom, exposure, auto EV, metered luma, signal, trim, and HMD size every five seconds.

The FLIR camera runs in lockstep with the game to preserve the render texture. The two independent performance throttles are the contour mask and target outline updates.

---

## Troubleshooting

**F10 does not open**
- Check general game input, then rebind **Settings Key** in F10 > Controls or the plugin `.cfg` file.

**FLIR is unavailable**
- Ensure `seethroughairframe.bundle` is next to the DLL and the log reports the feed shader.
- Press F1 and check for shader or bundle errors.

**Feed is too dark or too bright**
- Tune **Auto Exposure Brightness Target** first.
- Then tune FLIR Intensity, Gain, Contrast, Brightness, Gamma, and Black Level.
- Use **Auto Exposure Gain** and **Exposure Compensation** as manual trims after auto exposure.
- If the sky is in view, confirm **Sky Hold** is active in **Auto Exposure Debug**. Sky is excluded from metering automatically in beta.4.
- If auto exposure hunts, increase **Auto Exposure Deadband** or lower **Auto Exposure Speed**.

**Night image is too noisy or clips**
- Lower **Auto Exposure Brightness Target** to protect highlights.
- Raise native HMD resolution or lower resolution scale if pixelation is the issue.
- FLIR uses one auto-exposure target for day and night. Light Amp has its own independent auto-tune under the Vision tab.

**Contours do not appear**
- Verify Target Outline Style = Contour and scope is not Off in F8.
- Check Max Contour Targets and target range.
- Inspect the `Contour:` diagnostic line in the BepInEx log.

**HOTAS button is detected but does nothing**
- Use F10 > Controls > Bind, not the game's control menu.
- Hat switches and axes must be bound through the mod's capture UI.
- Clear and rebind if the device was replaced.

**The HMD window changed size after updating**
- The 2.0 migration converts the old pixel window into an angular projection, preserving its look at the default FOV.
- If the result is wrong, set **HMD Horizontal FOV** and **HMD Vertical FOV** in F10 > HMD. **Window Width/Height Pixels** now control native render resolution, not projected size.
- Vanilla FOV now changes how much of the HMD is visible. A narrower FOV magnifies and crops it; this is intended.

**F1 shows extra See-Through Airframe entries**
- F1 should show only **Crosshair Settings**, **Settings**, and **Vision Mode**.
- If extra entries appear, report the entry names with a fresh F11 report and log.
- Configuration Manager's own global controls and other plugins are not controlled by this mod.

---

## Build

Prerequisites: a Nuclear Option install, BepInEx 5.4.x (x64), Visual Studio 2022 with the .NET desktop workload/MSBuild, and Unity 2022.3.62f2 with the Vulkan module for shader-bundle builds. The script defaults to the local game and Unity paths; override them with `-GameDir` and `-UnityPath`.

Build and install the DX11 package:

```powershell
.\src\SeeThroughAirframe\build.ps1 -GraphicsApi D3D11 -Install
```

Build and install the Vulkan package:

```powershell
.\src\SeeThroughAirframe\build.ps1 -GraphicsApi Vulkan -Install
```

Rebuild only the plugin against an existing shader bundle:

```powershell
.\src\SeeThroughAirframe\build.ps1 -GraphicsApi D3D11 -SkipShader -Install
```

The DX11 package is `dist\SeeThroughAirframe-4.9.8.zip`; the Vulkan package is `dist\SeeThroughAirframe-Vulkan-4.9.8.zip`. Install only one package at a time; both use `BepInEx/plugins/SeeThroughAirframe`.

---

## Compatibility

- The mod restores its camera masks, layers, hidden renderers, and post-processing state on FLIR exit.
- F9 mode cycle, F10 settings, F8 editor, and F7 PNG reload remain independent.
- IR Glow is visual-only: it does not register IR sources with the game, change missile seekers, or alter AI targeting.
- Buildings never generate IR glow, including when burning.
- Existing crosshair presets and PNG paths remain compatible.
