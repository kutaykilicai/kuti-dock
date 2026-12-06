# Initial Zoom Out Review Report (Stage 5)

**Target:** `docs/plans/PLAN183-liquid-glass.md` (lines `1..65`, full file)

## Reviewer Status

| Reviewer | Status |
| --- | --- |
| `egm-zoom-out` | completed |
| `egm-inventive-catalyst` | completed (`Mode: REVIEW`) |

---

## Part 1: Zoom Out Architecture & Simplicity Audit (`egm-zoom-out`)

**Verdict:** The plan addresses a valid goal (GPU Liquid Glass aesthetics without repeating 1.7.4's CPU cost and low readability), but it is over-engineered, reinvents existing dependencies/utilities, and omits critical assembly-boundary and WPF composition architecture between `KutiDock` and `KutiDock.Mac`.

### Prioritized Findings (`egm-zoom-out`)

#### 1. Assembly Boundary Inversion & Unspecified Menu Bar / Mac Dock Integration — Severity: 🔴 Blocker
* **Reviewer Lens:** `egm-zoom-out`
* **Affected Scope:** Lines 16–22 (Hard requirements #2, #3); Lines 54–58 (Detailed Implementation Plan §2)
* **Discrepancy Description:** The plan places `LiquidGlassSurface`, `LiquidGlassEffect`, `ShaderCompiler`, and `BackdropCapture` inside `KutiDock` (`src/KutiDock/`) and states: `"LiquidGlassSurface host element used by the dock plate and menu bar plate; integrate into DockWindow and the menu bar where the current material is applied"`. However:
  1. The project dependency graph is `KutiDock` -> `KutiDock.Mac` -> `KutiDock.Core` (`src/KutiDock/KutiDock.csproj:36-37`, `src/KutiDock.Mac/KutiDock.Mac.csproj:27`). `MenuBarWindow`, `MenuBarGlass`, `MenuBarGlassTheme`, and `KutiDock.Mac.UI.DockWindow` / `BackdropWindow` live in `KutiDock.Mac`, which cannot reference `KutiDock`.
  2. `MenuBarWindow` (`src/KutiDock.Mac/UI/MenuBarWindow.cs:28,152-153,408-415`) renders its acrylic backdrop via a separate owned `AcrylicWindow` (`MenuBarGlass`, using DWM `DWMSBT_TRANSIENTWINDOW` / `SetWindowCompositionAttribute`), not a single WPF Border, and `MenuBars` does not currently branch on `Settings.Style` (`src/KutiDock/App.xaml.cs:389-469`).
  3. Introducing a third plate control (`LiquidGlassSurface`) also ignores existing `SmoothPlate` (`src/KutiDock/SmoothPlate.cs`) and `MenuBarGlassTheme.GlassPlate` (`src/KutiDock.Mac/UI/MenuBarGlassTheme.cs:126`), which are already duplicated across assemblies.
* **Rationale & Recommendation:** Either place any shared WPF glass surface/effect in `KutiDock.Mac` (where `KutiDock` already has `InternalsVisibleTo` access) or apply Liquid Glass only to the dock plate (`DockWindow` / `BackdropWindow`) and leave the 26 DIP full-width `MenuBarWindow` on its existing zero-CPU DWM `MenuBarGlass`. A 26 DIP bar spanning 2560 px has almost no interior for an edge-bevel SDF without turning the whole bar into a distorted edge, and `MenuBarWindow` already achieves >= 7:1–10:1 contrast at zero capture overhead. Specify whether `KutiDock.Mac.UI.DockWindow` / `BackdropWindow` (`MacDock == true`) is in scope or excluded.

#### 2. Reinventing `D3DCompile` P/Invoke When `Vortice.D3DCompiler` Is Already Shipped — Severity: 🔴 Blocker
* **Reviewer Lens:** `egm-zoom-out`
* **Affected Scope:** Lines 23–25 (Hard requirements #4); Lines 54–56 (Detailed Implementation Plan §2)
* **Discrepancy Description:** The plan proposes building a custom `ShaderCompiler (D3DCompile P/Invoke)` wrapper around `d3dcompiler_47.dll`. Yet `src/KutiDock.Mac/KutiDock.Mac.csproj:22` already references `Vortice.D3DCompiler` `3.8.3` (alongside `Vortice.Direct3D11` and `Vortice.DirectComposition`), and `THIRD-PARTY-NOTICES.md:49` confirms Vortice is already bundled inside `KutiDock.exe`.
* **Rationale & Recommendation:** Do not hand-roll `D3DCompile` P/Invoke and `ID3DBlob` COM interop. Reuse `Vortice.D3DCompiler.Compiler.Compile(...)` directly (or precompile `.ps` once if a shader compiler is available).

#### 3. Unspecified & Contradictory WPF `BlurEffect` + `ShaderEffect` Composition Data Flow — Severity: 🟡 Major
* **Reviewer Lens:** `egm-zoom-out`
* **Affected Scope:** Lines 16–17 (Hard requirements #2); Lines 42–44 (Optical model); Lines 54–58 (Detailed Implementation Plan §2)
* **Discrepancy Description:** The plan specifies `Blur = WPF BlurEffect (GPU) on the captured backdrop; lens = custom WPF ShaderEffect (HLSL ps_3_0)` and `"Frost: blend with pre-blurred backdrop (BlurEffect radius from frost)"`. In WPF, a single `UIElement` has only one `Effect` property. If `BlurEffect` is applied before `LiquidGlassEffect` on the same element chain, `LiquidGlassEffect` receives the already-blurred image on `s0`, smearing edge refraction and chromatic dispersion whenever `frost > 0` (especially `Frosted = 0.62`). Conversely, passing both sharp (`s0`) and `BlurEffect`-blurred (`s1`) samplers requires an extra offscreen `VisualBrush` / hidden visual element omitted from the plan. Furthermore, `LiquidGlassEffect` must sit strictly on a background sibling layer behind `SmoothPlate` contents so dock icons/text are not refracted.
* **Rationale & Recommendation:** Explicitly specify the minimal WPF visual-tree data flow (sibling background behind tiles/pills, and how `BlurEffect` feeds `LiquidGlassEffect` without blurring edge refraction or forcing redundant offscreen passes when `frost == 0`).

#### 4. Capture Strategy Paradox ("0 fps idle / ~4 fps on change") & 1.7.4 Tradeoff Regression — Severity: 🟡 Major
* **Reviewer Lens:** `egm-zoom-out`
* **Affected Scope:** Lines 18–22 (Hard requirements #3); Lines 55–56 (Detailed Implementation Plan §2)
* **Discrepancy Description:** Requirement 3 claims `"Capture is throttled (only on wallpaper change, window move/foreground change, or at most ~4 fps while something under the plate changes; 0 fps when idle or while a fullscreen game is foreground)"`. You cannot detect whether pixels under the plate changed without capturing first. In `ref-174-liquidglass-cpu.diff` (`CaptureSchedule.NextDelayMs:1031-1037` and `GlassBackdrop.cs:1456-1520`), achieving "capture when something changes" required polling `WDA_EXCLUDEFROMCAPTURE` + `DwmFlush()` + `BitBlt` + `Checksum` every 250 ms (`4 fps`) even when the desktop was completely idle—and doing two synchronous `DispatcherPriority.Send` round-trips per frame, causing system screenshot dropouts (`CHANGELOG.md:18,41-42`). Also, `DockWindow.cs:617` and `MenuBarWindow.cs:682` already run fullscreen detection (`Native.ForegroundIsFullscreenOn` / `FullscreenRule` / `ZOrderScan`) and hide the dock/menu bar (`_hiddenForFullscreen` / `_fullscreen`).
* **Rationale & Recommendation:** Reuse existing `DockWindow` / `MenuBarWindow` visibility & fullscreen state rather than reimplementing fullscreen-game detection in `BackdropCapture`. Resolve the "0 fps idle vs ~4 fps change detection" contradiction explicitly: either capture strictly on discrete Windows events (true 0 fps idle, no periodic `WDA_EXCLUDEFROMCAPTURE` flicker) or explicitly accept periodic 4 fps `BitBlt` polling + screenshot-dropout tradeoffs.

#### 5. YAGNI / Over-Engineering: 8 HM-dev3 Studio Presets, Droplet-Only `caustic`, and `liquidMotion` Rim Wobble — Severity: 🟡 Major
* **Reviewer Lens:** `egm-zoom-out`
* **Affected Scope:** Lines 11–15, 26–32 (Hard requirements #1, #5, #6); Lines 50–53, 59–62 (Detailed Implementation Plan §1, §3, §4)
* **Discrepancy Description:**
  1. **8 Studio Presets vs. Readability Floor:** In `/home/box/tools/ui-refs/liquid-glass/index.html:2005-2087`, 6 of the 8 presets (`Obsidian`, `iOS Bubble`, `Crystal`, `Hydro`, `Daylight`, `Feather Eco`) have `tintDensity` `0.00–0.10` and `frost` `0.00–0.11`. Requirement 1 enforces a calm frosted/tinted center (`>= 4.5:1` worst-case contrast), which in `DockMaterial.cs:23` requires ~76–80% opaque tint (`alpha 194` dark / `204` light). Once the center is clamped to that readability floor, those 6 presets become nearly indistinguishable on a 54 DIP dock, while adding preset storage, UI picker complexity, and a 48-case (`8 x 3 x 2`) contrast test matrix.
  2. **Droplet-Only `caustic`:** In `index.html:2389-2390`, `caustic` is only evaluated when `isDroplet > 0.5` (`type == 1`), not for `type == 0` bar/dock surfaces. Scaling `caustic` in Requirement 5 ports dead/wrong-surface studio code.
  3. **`liquidMotion` Rim Wobble via `SpringRun`:** Requirement 6 wires `liquidMotion` into `SpringRun`/`SpringSpec` (`src/KutiDock/SpringRun.cs`, which hooks `CompositionTarget.Rendering` at 60+ fps and does not exist in `KutiDock.Mac`) just to wobble the rim highlight on hover/press. Tiles already have spring icon magnification and hover fills, and animating shader uniforms at 60+ fps forces continuous GPU `BlurEffect` + `ShaderEffect` re-renders.
* **Rationale & Recommendation:** Drop `caustic` and `liquidMotion` rim-highlight wobble (YAGNI). Replace the 8 studio showcase presets with 1–2 purpose-built `Cam` presets (or `Liquid Glass` + `Klasik Akrilik` toggle + intensity slider) tuned directly for Kuti Dock's dark/light readability model.

#### 6. Geometry & Reuse Mismatch (`rounded-rect SDF` vs. `ContinuousCorner` Squircle, and `DockMaterial`/`MenuBarGlass` Reuse) — Severity: 🟡 Major
* **Reviewer Lens:** `egm-zoom-out`
* **Affected Scope:** Line 14 (Hard requirements #1); Lines 37–38 (Optical model); Lines 50–53 (Detailed Implementation Plan §1)
* **Discrepancy Description:** `SmoothPlate.cs:70`, `MenuBarGlassTheme.cs:186`, and `Native.SmoothRectRgn:319` all clip the dock plate and DWM region using `ContinuousCorner.RoundedRect` (squircle, `Smoothing = 0.6`). Using a circular `rounded-rect SDF` (`sdRoundedBox` in `index.html:2174`) in the HLSL shader will mismatch the clipped squircle corners, producing uneven rim/bevel thickness at corners (`ref-174` wrote `ContinuousCornerSdf` for this reason). Additionally, Plan §1 proposes a new `"readability floor function"` without specifying reuse of `DockMaterial.Over` / `Contrast` / `WorstCaseTextBackground` (`src/KutiDock.Core/DockMaterial.cs:73-126`) and `MenuBarGlass.WorstCaseBarBackground` (`src/KutiDock.Core/MenuBarGlass.cs:78-89`).
* **Rationale & Recommendation:** Align the shader SDF contour with `ContinuousCorner` (e.g., `sdSmoothBox` / superellipse), and reuse `DockMaterial` / `MenuBarGlass` blending & contrast helpers directly instead of creating parallel color/contrast math.

#### 7. `SettingsWindow` Save/Cancel Contract Violation ("live apply") & Missing Control Styles — Severity: 🟡 Major
* **Reviewer Lens:** `egm-zoom-out`
* **Affected Scope:** Lines 26–28 (Hard requirements #5); Line 59 (Detailed Implementation Plan §3)
* **Discrepancy Description:** `SettingsWindow.cs:69,115-151` explicitly states `"Değişiklikler Kaydet'e basınca uygulanır."` and clones `Settings` into `_s` so `Vazgeç` (Cancel) discards all edits. Adding `"live apply"` solely to the new preset ComboBox and intensity Slider breaks the dialog's Save/Cancel contract. Additionally, `SettingsStyles.xaml` has no `Slider` or `ComboBox` style (`ComboBox` is only styled via a private `StyleBudsCombo` helper in `SettingsWindow.cs:981`).
* **Rationale & Recommendation:** Follow `SettingsWindow`'s existing `_s` + `Kaydet` apply lifecycle (and `Pills` or shared `StyleBudsCombo` pattern) rather than adding an inconsistent live-apply path.

#### 8. Unspecified `Settings` Default/Migration Interaction (`DockStyle.Cam` vs. `EnableTransparency`) — Severity: 🟢 Nit
* **Reviewer Lens:** `egm-zoom-out`
* **Affected Scope:** Lines 26–28 (Hard requirements #5); Lines 52–53 (Detailed Implementation Plan §1)
* **Discrepancy Description:** `Settings.cs` defaults `Style` to `DockStyle.Cam` (enum `0`) and uses `Version` migration (`1..9`). The plan does not clarify how existing `ayarlar.json` files (without `GlassPreset`/`GlassIntensity`) default, nor how `"Kapalı (akrilik)"` behaves relative to `EnableTransparency == 0` (`Native.SystemTransparencyEnabled()`).
* **Rationale & Recommendation:** Ensure new properties on `Settings` have safe non-null/in-range defaults (`GlassIntensity = 60`, valid default preset) without requiring complex migration, and state explicitly that `EnableTransparency == 0` forces opaque fallback even if Liquid Glass is selected.

#### 9. Step 0 (`KutiDock.Tests.csproj`) Verification — Severity: 🟢 Nit
* **Reviewer Lens:** `egm-zoom-out`
* **Affected Scope:** Lines 47–49 (Detailed Implementation Plan §0)
* **Observation:** Verified in `tests/KutiDock.Tests/KutiDock.Tests.csproj:15-19` that `DockLayout.cs` and `Bouncer.cs` are linked while `src/KutiDock.Mac/Core/DockMetrics.cs`, `DockSlot.cs`, and `BounceKind.cs` are separate unlinked files. Step 0 is accurate and well-scoped.

---

## Part 2: Inventive Catalyst Review (`egm-inventive-catalyst`, `Mode: REVIEW`)

### Finding 1 — Severity: 🟡 Major
* **Affected Scope:** Hard Requirements §3, §6 & Detailed Implementation Plan §2 (`BackdropCapture`, lines 18–22, 31–32, 56–57)
* **False Compromise:** The plan adopts 1.7.4's `WDA_EXCLUDEFROMCAPTURE` + `BitBlt` mechanism ("same technique as 1.7.4") and accepts a hard tradeoff between **backdrop freshness** and **CPU/DWM overhead + screenshot blackout**: it throttles backdrop capture to `~4 fps` when underlying content changes (`0 fps` idle) while simultaneously driving `60+ fps` GPU shader effects and `SpringRun`/`SpringSpec` rim wobble. In `ref-174-liquidglass-cpu.diff` (`GlassBackdrop.ProcessFrame`, lines 1456–1505, 1574–1633), that capture technique requires per-instance `EnumWindows` + synchronous UI-thread `DispatcherPriority.Send` calls to toggle `SetWindowDisplayAffinity`, a blocking `DwmFlush()` (~16 ms stall during which system screenshots omit the window), `BitBlt`, and CPU-side buffer copies. Furthermore, running `BackdropCapture` across both `DockWindow` and the menu bar plate risks duplicate `DwmFlush`/`BitBlt` stalls and conflicting process-wide window-affinity mutations.
* **Proposed Resolution:**
  * **Extraction / Intermediary:** Extract backdrop acquisition into a single shared capture coordinator/intermediary serving both the dock plate and menu bar plate so affinity toggling, `DwmFlush`, and screen reads are serialized once per dirty tick rather than duplicated per surface.
  * **Segmentation + Preliminary Action:** Segment the desktop backdrop into (a) the static desktop wallpaper (cached once on startup and refreshed only on wallpaper/display change—zero `WDA_EXCLUDEFROMCAPTURE`, zero `DwmFlush`, zero `BitBlt`, allowing smooth 60+ fps dock slide/hover when no window overlaps the plate) and (b) dynamic overlapping-window capture triggered only when another visible window's bounds actually intersect the plate rectangle.
* **Secondary Liabilities:**
  * A shared capture intermediary adds cross-window lifecycle coordination and multi-monitor coordinate mapping between dock and menu bar.
  * Wallpaper-vs-window segmentation requires tracking wallpaper changes and window z-order/rect intersections, and could miss third-party desktop widgets/overlays if they do not register as standard intersecting windows.

### Finding 2 — Severity: 🟡 Major
* **Affected Scope:** Hard Requirements §1, §5, Optical Model, & Detailed Implementation Plan §1, §4 (lines 11–15, 26–30, 42–43, 52, 60–61)
* **False Compromise:** To prevent 1.7.4's readability failure, the plan grafts the static worst-case tint floor from `DockMaterial.WorstCaseTextBackground` (`DockMaterial.cs` lines 23, 121–126: ~76%–80% opaque `AcrylicTintAbgr` tested against pure `#FFFFFF`/`#000000`) and `MenuBarGlass.WorstCaseBarBackground` (`MenuBarGlass.cs` lines 78–89) directly onto the center of all 8 HM-dev3 presets across all intensity levels `{0, 50, 100}`. Because static Windows acrylic is blind to the pixels behind it, it must enforce worst-case opacity at all times; applying that same static floor to a GPU shader that already possesses the captured backdrop creates a false compromise where **readability** (`>= 4.5:1`) forces clear/tinted presets (`Crystal`, `iOS Bubble`, `Hydro`, `Burgundy`, `Feather Eco`) to collapse into near-identical ~76–80% opaque acrylic slabs even over friendly wallpapers.
* **Proposed Resolution:**
  * **Dynamics** (with **Beforehand Cushioning**): Dynamically adapt center tint/dimming to the *actual* backdrop rather than a fixed worst-case alpha—either by clamping/remapping center backdrop luminance inside the `ps_3_0` shader (preserving preset `tint`/`tintDensity` on compatible wallpapers while smoothly engaging a contrast ceiling/floor whenever real pixels approach worst-case white/black, so `>= 4.5:1` still holds on `#FFFFFF`/`#000000`) or by scaling center tint dynamically from captured backdrop luminance. Retain the static `DockMaterial`/`MenuBarGlass` floor as the **Beforehand Cushioning** fallback when capture/shader is unavailable.
  * **Segmentation** (optional complement): Apply localized readability scrims/pills directly behind text and icons rather than forcing uniform ~80% opacity across the entire plate body.
* **Secondary Liabilities:**
  * Dynamic luminance clamping causes glass opacity/brightness to shift subtly as high-contrast windows move beneath the plate, and requires unit/property tests across the full `[0, 1]` backdrop luminance curve rather than a single static composite formula.
  * Spatial scrim segmentation couples child label/pill layout geometry to the backdrop material layer.

### Finding 3 — Severity: 🟡 Major
* **Affected Scope:** Hard Requirements §2 & Optical Model (lines 16–17, 36–44, 54–58)
* **False Compromise:** The plan specifies `Blur = WPF BlurEffect (GPU) on the captured backdrop` and `lens = custom WPF ShaderEffect (HLSL ps_3_0)` while the optical model requires both sharp/refracted edge sampling (`Snell refraction` + `Chromatic dispersion`) and `"Frost: blend with pre-blurred backdrop (BlurEffect radius from frost)"` within `<= ~16` samples. In WPF, a single `UIElement` cannot stack `BlurEffect` and `ShaderEffect` on the same visual, and placing `BlurEffect` directly upstream of `LiquidGlassEffect` destroys the unblurred source (`s0`) needed for crisp edge refraction/dispersion in low-frost presets; conversely, performing a large-radius blur inside `ps_3_0` hits the `<= ~16` sample budget and yields noisy/banded frost.
* **Proposed Resolution:**
  * **Intermediary + Segmentation:** Split the backdrop pipeline into two explicit shader sampler inputs (`s0` = sharp captured backdrop, `s1` = pre-blurred backdrop) using a padded `VisualBrush` + `BlurEffect` intermediary (or a downsampled `RenderTargetBitmap` GPU intermediary) for `s1`. This lets the `ps_3_0` shader refract sharp edges from `s0` and blend frost from `s1` in a single pass with minimal texture fetches.
* **Secondary Liabilities:**
  * A `VisualBrush` + `BlurEffect` intermediary adds an extra WPF offscreen render pass and requires capturing a padded backdrop margin (`>= BlurRadius`) around the plate with post-effect clipping to prevent `BlurEffect` from bleeding transparent border pixels inward.

### Finding 4 — Severity: 🟢 Nit
* **Affected Scope:** Hard Requirements §4 & Detailed Implementation Plan §4 (lines 23–25, 61–62)
* **False Compromise:** Accepting `"no fxc on the Linux build box"` as reason to defer all real HLSL compilation to runtime `D3DCompile` on Windows—while Step 4 tests only verify `"HLSL resource contains main entry and register count matches packing"` and Step 8 prohibits running on the user's PC—creates an unverified gap where `ps_3_0` instruction-limit overflows or HLSL compile errors silently degrade the feature to 1.8.2 acrylic in production.
* **Proposed Resolution:**
  * **Preliminary Action:** Make precompiled `.ps` bytecode (compiled via Wine/`d3dcompiler_47` or `vkd3d` and checked in with a hash-sync unit test against `LiquidGlass.hlsl`) the primary embedded shader artifact, keeping runtime `D3DCompile` + acrylic fallback strictly as **Beforehand Cushioning**.
* **Secondary Liabilities:**
  * Introduces a checked-in binary `.ps` artifact and requires a test-enforced source hash check so edits to `LiquidGlass.hlsl` cannot ship stale bytecode.
