# Kuti Dock 1.8.3 — HM-dev3 Liquid Glass (GPU) for dock and menu bar

## Goal
Port the optical model of HM-dev3/liquid-glass v3.0 (MIT, single-file WebGL2, reference copy at
/home/box/tools/ui-refs/liquid-glass/index.html) into Kuti Dock (C#/.NET 8 WPF, Windows 10/11) so the
dock plate and the top menu bar look like real liquid glass, while staying readable.

Base: branch kd-183-lg from 1.8.2 (commit 162162f, which is what runs on the user's PC). Version 1.8.3.

## Hard requirements
1. Readability first. 1.7.4 (CPU lens + capture, see /workspace/kuti-dock-re/lg183/ref-174-liquidglass-cpu.diff)
   was rejected as too transparent/unreadable; 1.7.5 replaced it with plain acrylic. Target = Apple dock:
   the center of every plate is a calm frosted, tinted surface (text/icon contrast >= 4.5:1 against the
   worst-case backdrop, reuse DockMaterial.Contrast / WorstCase* helpers); refraction, chromatic dispersion
   and the light rim live only in an edge band (rounded-rect SDF, band width = preset bevel * thickness).
2. GPU only. No CPU blur, no per-pixel CPU loops per frame. Blur = WPF BlurEffect (GPU) on the captured
   backdrop; lens = custom WPF ShaderEffect (HLSL ps_3_0).
3. Backdrop source: BitBlt of the screen rectangle behind the plate, with SetWindowDisplayAffinity
   (WDA_EXCLUDEFROMCAPTURE) on the dock/menu-bar windows so they do not capture themselves (same technique
   as 1.7.4). Capture is throttled (only on wallpaper change, window move/foreground change, or at most
   ~4 fps while something under the plate changes; 0 fps when idle or while a fullscreen game is foreground).
   If capture or shader is unavailable, fall back to the current 1.8.2 acrylic material unchanged.
4. Shader compile: no fxc on the Linux build box. Ship the .hlsl as an embedded resource and compile it at
   runtime with D3DCompile from d3dcompiler_47.dll (present on Win10/11), target ps_3_0, cache bytes;
   on failure -> fallback (3). (Optionally also check in precompiled .ps bytes if a compiler is available.)
5. Settings panel: "Cam" section with a preset ComboBox (the 8 HM-dev3 presets: Obsidian, iOS Bubble,
   Crystal, Hydro, Burgundy, Frosted, Daylight, Feather Eco, exact parameter values copied from PRESETS in
   index.html), an intensity Slider 0-100 % (default 60), and an "Kapalı (akrilik)" option. Persist in Settings.
   Intensity scales refraction/dispersion/rim/caustic only; it never lowers center tint below the
   readability floor.
6. Spring physics: HM-dev3 liquidMotion -> existing SpringRun/SpringSpec for hover/press wobble of the rim
   highlight (no new timers).
7. MIT notice of HM-dev3/liquid-glass appended to THIRD-PARTY-NOTICES.md.
8. No behavior change elsewhere; no GitHub push; nothing runs on the user's PC.

## Optical model (to port, per pixel in ps_3_0)
- Edge mask m = smoothstep over SDF distance in the bevel band; center m=0.
- Surface normal from SDF gradient * bevel; Snell refraction (ior) offset of backdrop UV, scaled by thickness,
  lensZoom and intensity*m.
- Chromatic dispersion: sample R/G/B with slightly different ior (dispersion), only where m>0.
- Fresnel (Schlick, fresnel param) + specular from lightAzimuth/lightElevation -> rim light.
- Frost: blend with pre-blurred backdrop (BlurEffect radius from frost). Tint with tint/tintDensity plus
  the readability tint from DockMaterialSpec/MenuBarGlassSpec in the center.
- Keep within ps_3_0 limits (<= ~16 samples).

## Detailed Implementation Plan
0. Fix test build first: tests/KutiDock.Tests/KutiDock.Tests.csproj links DockLayout.cs/Bouncer.cs but the
   decompiled 1.8.x split DockMetrics, DockSlot, BounceKind into separate files; link those so `dotnet test`
   builds; record baseline pass count.
1. KutiDock.Core (pure, testable on Linux): LiquidGlassPreset record + LiquidGlassPresets.All (8, values
   from index.html), LiquidGlassOptics (Schlick fresnel, Snell offset, edge mask/SDF, dispersion offsets,
   shader-constant packing from preset+intensity+theme), readability floor function, Settings fields
   (GlassPreset string id, GlassIntensity int, default preset chosen for readability).
2. KutiDock (WPF): Effects/LiquidGlass.hlsl (embedded), LiquidGlassEffect : ShaderEffect with
   DependencyProperties mapped to registers, ShaderCompiler (D3DCompile P/Invoke), BackdropCapture
   (BitBlt + WDA_EXCLUDEFROMCAPTURE, throttle, fullscreen-game pause), LiquidGlassSurface host element used by
   the dock plate and menu bar plate; integrate into DockWindow and the menu bar where the current material
   is applied, with fallback to existing acrylic.
3. SettingsWindow: preset ComboBox + intensity Slider (+ off), live apply.
4. Tests (xUnit, Core only): presets match index.html values, count 8; optics math; constants packing ranges;
   contrast >= 4.5:1 for every preset x intensity {0,50,100} x dark/light on worst-case backdrops; settings
   round-trip and default; HLSL resource contains main entry and register count matches packing.
5. Version 1.8.3 in KutiDock.csproj, CHANGELOG entry (Turkish), THIRD-PARTY-NOTICES MIT block.
6. Build: dotnet test; dotnet publish src/KutiDock -c Release -r win-x64 --self-contained -p:PublishSingleFile=true
   -p:EnableWindowsTargeting=true; commit locally on kd-183-lg (no push).

## Revisions after EGM review (docs/plans/egm183/*.md) — these OVERRIDE anything above
R1 (blocker, assembly boundary): The active dock is the Mac dock (Settings.MacDock = true):
   KutiDock.Mac.UI.DockWindow + BackdropWindow, and the top bar is KutiDock.Mac.UI.MenuBarWindow (+ AcrylicWindow,
   MenuBarGlass, MenuBarGlassTheme). Dependency graph is KutiDock -> KutiDock.Mac -> KutiDock.Core, so ALL WPF
   glass code (LiquidGlassEffect, shader loading, BackdropCapture, LiquidGlassLayer) goes in
   src/KutiDock.Mac/Glass/. Pure math/presets go in src/KutiDock.Core/LiquidGlass*.cs. Classic (non-Mac) dock
   SmoothPlate is out of scope (unchanged). Reuse MenuBarGlassTheme.GlassPlate / BackdropWindow instead of a
   new plate control: the liquid-glass layer is a background sibling BEHIND icons/text, never an Effect on
   content (icons/text must not be refracted).
R2 (blocker, compiler): use the already-referenced Vortice.D3DCompiler (Compiler.Compile, "main", "ps_3_0")
   at runtime on Windows; cache bytecode in memory; any exception -> fallback to existing 1.8.2 material.
   No hand-written D3DCompile P/Invoke. The .hlsl is an EmbeddedResource of KutiDock.Mac AND linked into the
   test project as a content file so Linux tests can check it statically.
R3 (blur data flow): two samplers. s0 = sharp captured backdrop (implicit input via ImageBrush on the layer),
   s1 = same capture downscaled 1/8 with GDI StretchBlt(HALFTONE) into a small DIB (one GDI call, no per-pixel
   C# loop) and passed as a second ImageBrush sampler; shader uses bilinear s1 + 5-9 taps for frost, s0 only
   for refraction/dispersion in the edge band. No WPF BlurEffect, no RenderTargetBitmap (software).
   Capture rect padded by 8 px and clamped to the monitor.
R4 (capture schedule): event driven only, no polling: capture on (a) layer shown/resized/moved,
   (b) wallpaper change (SystemEvents.UserPreferenceChanged / WM_SETTINGCHANGE SPI_SETDESKWALLPAPER),
   (c) WinEvent hooks EVENT_SYSTEM_FOREGROUND, EVENT_OBJECT_LOCATIONCHANGE (top-level windows only),
   EVENT_SYSTEM_MINIMIZEEND/START, debounced 120 ms, max 4 captures/s. Skip while the dock/menu bar is hidden
   or in its existing fullscreen state (_hiddenForFullscreen / _fullscreen) — reuse, do not re-detect.
   WDA_EXCLUDEFROMCAPTURE: set on the dock/menubar windows permanently while liquid glass is ON (documented
   trade-off: dock/menu bar not visible in screenshots/recordings), cleared when the setting is OFF. This
   avoids the 1.7.4 per-frame toggling flicker.
R5 (presets vs readability): keep all 8 presets (user request) but presets only drive the EDGE (ior,
   thickness, bevel, dispersion, caustic->rim intensity, fresnel, specular, light azimuth/elevation, tint
   hue at the rim, lensZoom at edge). Center = existing DockMaterialSpec / MenuBarGlassSpec readability tint
   over the frosted s1 sample; readability floor: center tint alpha >= spec alpha (dark 194 / light 204),
   regardless of preset/intensity. Intensity 0..100 scales edge effects only. Default preset "Frosted",
   intensity 60. Option "Kapalı" (off) = exact 1.8.2 material.
R6 (geometry): edge band SDF uses the same corner radius the plate already uses (rounded rect, radius from
   existing constants); band width = clamp(bevel*thickness*0.35, 4, 14) DIP for the dock, clamp(...,2,5) DIP
   for the 26 DIP menu bar (bottom edge + rim only).
R7 (settings UI): src/KutiDock.Mac/UI/SettingsWindow.cs — add a "Cam" group: ComboBox (Kapalı + 8 presets,
   Turkish label "Cam stili"), Slider "Cam yoğunluğu" 0-100, reuse existing control styles; follow the
   window's existing save/apply contract (preview while open is allowed only if the window already does live
   preview; otherwise apply on save). Persist in DockConfig/Settings (whichever the Mac settings window uses)
   with defaults and backward compatible JSON (missing fields -> defaults).
R8 (spring): liquidMotion -> SpringSpec (stiffness/damping) of an existing SpringRun that eases the rim
   highlight position toward the hovered icon (dock only). No new DispatcherTimer.
R9 (tests): Step 0 = add Compile links for DockMetrics.cs, DockSlot.cs, BounceKind.cs (+ any other split
   type) in tests csproj; baseline must build. New tests in tests/KutiDock.Tests/V183LiquidGlassTests.cs.
