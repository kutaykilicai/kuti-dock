# Comprehension Test Report (Stage 6)

**Target:** `docs/plans/PLAN183-liquid-glass.md` (`FeatureRange: 1..45`, `DetailedRange: 46..65`)  
**Context Isolation:** Isolated (`no GoldfishContext`, `no document standard`)

## Reviewer Status

| Reviewer | Status |
| --- | --- |
| `egm-comprehension` | completed |

---

## Verbatim Paraphrases

**What this proposes**

- **FeatureRange (lines 1–45):** This document proposes porting the WebGL2 optical model from HM-dev3/liquid-glass v3.0 into Kuti Dock 1.8.3 (a C#/.NET 8 WPF app for Windows 10/11) to render a liquid-glass effect on the dock plate and top menu bar. To preserve readability (>= 4.5:1 text/icon contrast against worst-case backdrops), the center of each plate stays a calm frosted and tinted surface while refraction, chromatic dispersion, and rim lighting are confined to an edge bevel band, executed on the GPU via WPF `BlurEffect`, a runtime-compiled `ps_3_0` HLSL `ShaderEffect`, and throttled `BitBlt` screen capture (with fallback to 1.8.2 acrylic). It also specifies a "Cam" settings section (8 presets, a 0–100% intensity slider defaulting to 60, and an acrylic-off option), hover/press rim-wobble via existing spring physics, and an MIT notice in `THIRD-PARTY-NOTICES.md`.
- **DetailedRange (lines 46–65):** The plan proposes a seven-step (0–6) implementation sequence starting with fixing the `KutiDock.Tests` build by linking split source files and recording a baseline pass count. It then adds pure presets, optics math, shader-constant packing, a readability floor function, and settings fields to `KutiDock.Core`; builds the WPF `LiquidGlass.hlsl`, `LiquidGlassEffect`, `ShaderCompiler`, throttled `BackdropCapture`, and `LiquidGlassSurface` host element integrated into `DockWindow` and the menu bar with acrylic fallback; wires live-applying settings in `SettingsWindow`; adds Core-only xUnit tests covering presets, optics, worst-case contrast, settings, and HLSL sanity; updates version, Turkish changelog, and notices; and runs `dotnet test` plus a self-contained `win-x64` publish on Linux before committing locally on `kd-183-lg`.

**How the existing system works, per this document**

- **FeatureRange (lines 1–45):** Kuti Dock 1.8.2 (branch `kd-183-lg` from commit `162162f`) is a C#/.NET 8 WPF application on Windows 10/11 whose dock plate and top menu bar currently use plain acrylic (introduced in 1.7.5 after a 1.7.4 CPU-lens + `BitBlt`/`WDA_EXCLUDEFROMCAPTURE` attempt was rejected as unreadable). The existing codebase already provides `DockMaterial.Contrast` / `WorstCase*` helpers, `DockMaterialSpec` / `MenuBarGlassSpec` for readability tinting, `Settings` persistence, and `SpringRun` / `SpringSpec` animation primitives, while builds run on a Linux box that has no `fxc` compiler.
- **DetailedRange (lines 46–65):** Currently, `tests/KutiDock.Tests/KutiDock.Tests.csproj` fails to build because it links `DockLayout.cs` and `Bouncer.cs`, whereas a decompiled 1.8.x split `DockMetrics`, `DockSlot`, and `BounceKind` into separate files that are not yet linked. The existing `KutiDock` WPF app applies its current material inside `DockWindow` and the menu bar, has a `SettingsWindow` and `KutiDock.csproj`, and tracks releases in `THIRD-PARTY-NOTICES.md` and a changelog.

---

## Prioritized Findings

### 1. Undefined `SpringRun`/`SpringSpec` and `liquidMotion` Integration — Severity: 🟡 Major
* **Reviewer Lens:** `egm-comprehension`
* **Affected Scope:** Lines 31–32 (Hard requirement 6); Lines 46–65 (Detailed Implementation Plan)
* **Discrepancy Description & Rationale:** Hard requirement 6 states `HM-dev3 liquidMotion -> existing SpringRun/SpringSpec for hover/press wobble of the rim highlight (no new timers)`, but neither `SpringRun`/`SpringSpec` nor `liquidMotion` is defined or explained anywhere in the document (no file path, API contract, how they advance without new timers, or which shader parameter receives the wobble). Furthermore, the Detailed Implementation Plan (Step 2, lines 54–58) completely omits spring-physics integration.
* **Recommendation:** Define `SpringRun`/`SpringSpec` (location and tick mechanism), specify what `liquidMotion` drives on the rim highlight (e.g., `lightAzimuth`/offset or highlight boost), and add the wiring task explicitly to Step 2.

### 2. Undefined Readability Helpers and Missing Readability Floor Mathematical Contract — Severity: 🟡 Major
* **Reviewer Lens:** `egm-comprehension`
* **Affected Scope:** Lines 13–14, 29–30, 42–43, 51–53 (Hard requirements 1 & 5, Optical model, Step 1)
* **Discrepancy Description & Rationale:** Several project-specific types and helpers (`DockMaterial.Contrast`, `WorstCase*`, `DockMaterialSpec`, `MenuBarGlassSpec`) are referenced without defining what they do, where they live, or what worst-case backdrop colors they test against. Similarly, the document references a `readability floor` (line 30) and `readability floor function` (line 52) without explaining its inputs/outputs or how "tint with `tint`/`tintDensity` plus the readability tint from `DockMaterialSpec`/`MenuBarGlassSpec`" (lines 42–43) is mathematically combined so contrast stays >= 4.5:1.
* **Recommendation:** Briefly document the role/location of `DockMaterial.Contrast`, `WorstCase*`, `DockMaterialSpec`, and `MenuBarGlassSpec`, and state the exact contract of the readability floor function (inputs, output clamping/blending behavior).

### 3. Unexplained `BlurEffect` + `ShaderEffect` Composition in `LiquidGlassSurface` — Severity: 🟡 Major
* **Reviewer Lens:** `egm-comprehension`
* **Affected Scope:** Lines 16–17, 38–43, 54–58 (Hard requirement 2, Optical model, Step 2)
* **Discrepancy Description & Rationale:** Lines 16–17 state `Blur = WPF BlurEffect (GPU) on the captured backdrop; lens = custom WPF ShaderEffect (HLSL ps_3_0)`, and lines 38–42 require sampling both the unblurred backdrop (for refraction and chromatic dispersion) and a pre-blurred backdrop (for frost). Because a WPF `ShaderEffect` does not automatically receive a separate `BlurEffect` pass as an input without explicit composition (e.g., two visual layers, an offscreen `RenderTargetBitmap`, or two `Sampler` inputs), leaving `LiquidGlassSurface host element` (line 56) undefined leaves a key architectural link unexplained.
* **Recommendation:** Explain how `LiquidGlassSurface` composes the sharp and `BlurEffect`-blurred backdrop textures and feeds them into `LiquidGlassEffect`.

### 4. Unspecified Change-Detection, Fullscreen, Wallpaper, and Fallback Mechanisms — Severity: 🟡 Major
* **Reviewer Lens:** `egm-comprehension`
* **Affected Scope:** Lines 18–22, 55–56 (Hard requirement 3, Step 2)
* **Discrepancy Description & Rationale:** Throttling rules depend on detecting "wallpaper change, window move/foreground change, or at most ~4 fps while something under the plate changes; 0 fps when idle or while a fullscreen game is foreground" (lines 20–21), and fallback triggers "If capture or shader is unavailable" (line 22). The document does not explain how `BackdropCapture` detects changes under the plate without capturing, how fullscreen-game or wallpaper changes are detected (existing helpers vs. new Win32 hooks/APIs), or what exact failure conditions count as capture being unavailable.
* **Recommendation:** State the detection mechanisms (or reference existing project utilities if any) for backdrop-dirty, wallpaper, and fullscreen-game detection, and specify the capture failure conditions that trigger the acrylic fallback.

### 5. `caustic` Inconsistency and Missing Optical Parameter Types/Ranges/Units — Severity: 🟡 Major
* **Reviewer Lens:** `egm-comprehension`
* **Affected Scope:** Lines 27–30, 36–44, 50–51 (Hard requirement 5, Optical model, Step 1)
* **Discrepancy Description & Rationale:** Line 29 states `Intensity scales refraction/dispersion/rim/caustic only`, introducing `caustic`, which appears nowhere in `## Optical model` (lines 36–44) or `LiquidGlassOptics` (lines 50–51). Additionally, the optical model relies on 11 parameter names (`bevel`, `thickness`, `ior`, `lensZoom`, `dispersion`, `fresnel`, `lightAzimuth`, `lightElevation`, `frost`, `tint`, `tintDensity`) copied from an external `index.html` without stating their types, value ranges, or units (e.g., pixels vs. normalized UV, degrees vs. radians) inside the plan.
* **Recommendation:** Clarify whether caustics are part of the `ps_3_0` shader port (and describe them in `## Optical model` if so, or remove `caustic` from line 29 if not), and include a brief parameter summary with units/ranges.

### 6. Ambiguous Off-State Representation, Untranslated UI Labels, and Unnamed Default Preset — Severity: 🟡 Major
* **Reviewer Lens:** `egm-comprehension`
* **Affected Scope:** Lines 26–28, 53, 59 (Hard requirement 5, Step 1, Step 3)
* **Discrepancy Description & Rationale:** It is ambiguous whether `"Kapalı (akrilik)"` (off) is a 9th option inside the preset `ComboBox` or a separate UI toggle (`preset ComboBox + intensity Slider (+ off)` on line 59), and what `GlassPreset` / `GlassIntensity` values represent the off state in `Settings`. Also, line 53 says `default preset chosen for readability` without naming which of the 8 presets is selected as the default.
* **Recommendation:** Specify the exact UI control and `Settings` representation for the off state, translate/gloss the Turkish UI labels (`"Cam"`, `"Kapalı (akrilik)"`) for readers, and name the chosen default preset.

### 7. Missing Project Paths and Material Hook-Point Identifiers in Steps 0–2 — Severity: 🟡 Major
* **Reviewer Lens:** `egm-comprehension`
* **Affected Scope:** Lines 47–58 (Detailed Implementation Plan Steps 0, 1, and 2)
* **Discrepancy Description & Rationale:** Step 0 refers to `the decompiled 1.8.x` splitting `DockMetrics`, `DockSlot`, and `BounceKind` without stating where those files are located or why `KutiDock.Tests` links `.cs` files directly rather than referencing `KutiDock.Core` (introduced in Step 1 without stating whether `KutiDock.Core` is an existing project or a new one). Step 2 names `DockWindow` and `the menu bar` without identifying the menu bar's class/file or where the current acrylic material is applied.
* **Recommendation:** Clarify whether `KutiDock.Core` already exists (and its path), list the source locations of `DockMetrics`/`DockSlot`/`BounceKind`, and name the menu bar type and existing material hook points.

### 8. Ambiguous Shader Cache Persistence and Linux Core Test Access to `.hlsl` — Severity: 🟢 Nit
* **Reviewer Lens:** `egm-comprehension`
* **Affected Scope:** Lines 24–25, 61–62 (Hard requirement 4, Step 4)
* **Discrepancy Description & Rationale:** Line 24 says `cache bytes` without specifying whether compiled shader bytecode is cached in memory only or persisted to disk. Lines 61–62 state `(xUnit, Core only)` tests verify `HLSL resource contains main entry and register count matches packing`, whereas `Effects/LiquidGlass.hlsl` is embedded in `KutiDock` (WPF) and `dotnet test` in Step 6 omits `-p:EnableWindowsTargeting=true`, leaving it unclear how a Core-only test on Linux reads the `.hlsl` asset.
* **Recommendation:** State whether shader byte caching is in-memory or disk-backed, and clarify how the Core test locates `Effects/LiquidGlass.hlsl` on Linux (e.g., relative file path vs. linked resource).

### 9. Terse Target-Execution Note, Omitted `ps_3_0` Instruction Budget, and Informal Changelog Reference — Severity: 🟢 Nit
* **Reviewer Lens:** `egm-comprehension`
* **Affected Scope:** Lines 26, 28, 34, 44, 63 (Hard requirements 5 & 8, Optical model, Step 5)
* **Discrepancy Description & Rationale:** `"nothing runs on the user's PC"` (line 34) is terse until lines 23 and 64 reveal the Linux-to-Windows cross-publish workflow; `"ps_3_0 limits (<= ~16 samples)"` (line 44) only cites sample count without noting D3D9 `ps_3_0` instruction-slot limits; and Step 5 cites `CHANGELOG` without its filename (`CHANGELOG.md`).
* **Recommendation:** Add a brief note explaining the Linux-only build/no-target-execution constraint upfront, note the `ps_3_0` instruction budget alongside sample count, and give the exact changelog filename.
