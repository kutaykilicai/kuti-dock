using KutiDock.Core;
using Xunit;

namespace KutiDock.Tests;

/// <summary>
/// 1.7.9: Üst menü çubuğu Apple Liquid Glass tokenları, WCAG kontrastı (koyu ≥ 10:1 / ≥ 7:1, açık ≥ 7:1),
/// opak yedek, sol hap kontrol modeli, Uygulamalar/Pencereler/Pencere Menüsü kuralları ve ≥ 2 sn örnekleme politikası.
/// </summary>
public class V179Tests
{
    [Fact]
    public void MenuBarGlass_DarkTransparent_MeetsHighContrastTargets()
    {
        var spec = MenuBarGlass.For(dark: true, transparencyEnabled: true);
        Assert.True(spec.Acrylic);

        uint barBg = MenuBarGlass.WorstCaseBarBackground(dark: true, transparencyEnabled: true);
        double barPrimary = DockMaterial.Contrast(spec.FgArgb, barBg);
        double barSecondary = DockMaterial.Contrast(DockMaterial.Over(spec.FgSecondaryArgb, barBg), barBg);
        double barMuted = DockMaterial.Contrast(DockMaterial.Over(spec.FgMutedArgb, barBg), barBg);

        Assert.True(barPrimary >= 10.0, $"Koyu birincil metin kontrastı {barPrimary:F2} < 10");
        Assert.True(barSecondary >= 7.0, $"Koyu ikincil metin kontrastı {barSecondary:F2} < 7");
        Assert.True(barMuted >= 7.0, $"Koyu soluk metin kontrastı {barMuted:F2} < 7");

        foreach (var state in new[] { MenuBarPillState.Idle, MenuBarPillState.Hover, MenuBarPillState.Active })
        {
            uint pillBg = MenuBarGlass.WorstCasePillBackground(dark: true, state, transparencyEnabled: true);
            double pillPrimary = DockMaterial.Contrast(spec.FgArgb, pillBg);
            double pillSecondary = DockMaterial.Contrast(DockMaterial.Over(spec.FgSecondaryArgb, pillBg), pillBg);
            Assert.True(pillPrimary >= 10.0, $"Koyu hap ({state}) birincil kontrastı {pillPrimary:F2} < 10");
            Assert.True(pillSecondary >= 7.0, $"Koyu hap ({state}) ikincil kontrastı {pillSecondary:F2} < 7");
        }

        uint popupBg = MenuBarGlass.WorstCasePopupBackground(dark: true, transparencyEnabled: true);
        Assert.True(DockMaterial.Contrast(spec.FgArgb, popupBg) >= 10.0);
        Assert.True(DockMaterial.Contrast(DockMaterial.Over(spec.FgSecondaryArgb, popupBg), popupBg) >= 7.0);
    }

    [Fact]
    public void MenuBarGlass_LightTransparent_MeetsWcagContrastTargets()
    {
        var spec = MenuBarGlass.For(dark: false, transparencyEnabled: true);
        Assert.True(spec.Acrylic);

        uint barBg = MenuBarGlass.WorstCaseBarBackground(dark: false, transparencyEnabled: true);
        double barPrimary = DockMaterial.Contrast(spec.FgArgb, barBg);
        double barSecondary = DockMaterial.Contrast(DockMaterial.Over(spec.FgSecondaryArgb, barBg), barBg);
        double barMuted = DockMaterial.Contrast(DockMaterial.Over(spec.FgMutedArgb, barBg), barBg);

        Assert.True(barPrimary >= 7.0, $"Açık birincil metin kontrastı {barPrimary:F2} < 7");
        Assert.True(barSecondary >= 7.0, $"Açık ikincil metin kontrastı {barSecondary:F2} < 7");
        Assert.True(barMuted >= 7.0, $"Açık soluk metin kontrastı {barMuted:F2} < 7");

        foreach (var state in new[] { MenuBarPillState.Idle, MenuBarPillState.Hover, MenuBarPillState.Active })
        {
            uint pillBg = MenuBarGlass.WorstCasePillBackground(dark: false, state, transparencyEnabled: true);
            Assert.True(DockMaterial.Contrast(spec.FgArgb, pillBg) >= 7.0);
            Assert.True(DockMaterial.Contrast(DockMaterial.Over(spec.FgSecondaryArgb, pillBg), pillBg) >= 7.0);
        }

        uint popupBg = MenuBarGlass.WorstCasePopupBackground(dark: false, transparencyEnabled: true);
        Assert.True(DockMaterial.Contrast(spec.FgArgb, popupBg) >= 7.0);
        Assert.True(DockMaterial.Contrast(DockMaterial.Over(spec.FgSecondaryArgb, popupBg), popupBg) >= 7.0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MenuBarGlass_OpaqueFallback_DisablesAcrylicAndPreservesContrast(bool dark)
    {
        var opaque = MenuBarGlass.For(dark, transparencyEnabled: false);

        Assert.False(opaque.Acrylic);
        Assert.Equal(0u, opaque.DwmBackdropTintArgb);
        Assert.Equal(0u, opaque.FallbackAcrylicTintAbgr);
        Assert.Equal(0u, opaque.PopupAcrylicTintAbgr);
        Assert.Equal(0xFFu, opaque.OpaqueFillArgb >> 24);
        Assert.Equal(0xFFu, opaque.PopupOpaqueFillArgb >> 24);
        Assert.All(opaque.BarFillStops, s => Assert.Equal(opaque.OpaqueFillArgb, s.Argb));
        Assert.All(opaque.PopupFillStops, s => Assert.Equal(opaque.PopupOpaqueFillArgb, s.Argb));

        uint barBg = MenuBarGlass.WorstCaseBarBackground(dark, transparencyEnabled: false);
        Assert.Equal(opaque.OpaqueFillArgb, barBg);
        Assert.True(DockMaterial.Contrast(opaque.FgArgb, barBg) >= 10.0);
        Assert.True(DockMaterial.Contrast(DockMaterial.Over(opaque.FgSecondaryArgb, barBg), barBg) >= 7.0);
    }

    [Fact]
    public void MenuBarGlass_DesignTokensAndHairlineInvariants()
    {
        Assert.Equal(26.0, MenuBarGlass.BarHeightDip);
        Assert.Equal(12.0, MenuBarGlass.FlyoutCornerRadius);
        Assert.Equal(16.0, MenuBarGlass.ControlPanelCornerRadius);
        Assert.Equal(13.0, MenuBarGlass.MenuFontSize);
        Assert.Equal(0xFF0A84FFu, MenuBarGlass.AccentRgb);
        Assert.Contains("Segoe UI Variable Text", MenuBarGlass.FontFamilyName);
        Assert.Contains("Segoe UI", MenuBarGlass.FontFamilyName);

        foreach (bool dark in new[] { true, false })
        {
            var s = MenuBarGlass.For(dark, transparencyEnabled: true);
            Assert.Equal(0xFF0A84FFu, s.AccentArgb);
            Assert.Equal(0xFF0A84FFu, s.SwitchOnTrackArgb);
            Assert.True((s.TopHairlineArgb >> 24) > (s.BottomHairlineArgb >> 24));
            Assert.True((s.PopupRimTopArgb >> 24) > (s.PopupRimBottomArgb >> 24));
        }
    }

    [Fact]
    public void PersonalizeParsers_HandleSystemAndAppsFallback()
    {
        Assert.True(MenuBarGlass.DarkFromPersonalize(null, null));
        Assert.True(MenuBarGlass.DarkFromPersonalize(0, 1));   // SystemUsesLightTheme öncelikli
        Assert.False(MenuBarGlass.DarkFromPersonalize(1, 0));
        Assert.False(MenuBarGlass.DarkFromPersonalize(null, 1)); // SystemUsesLightTheme yoksa AppsUseLightTheme yedeği
        Assert.True(MenuBarGlass.DarkFromPersonalize(null, 0));

        Assert.True(MenuBarGlass.TransparencyFromPersonalize(null));
        Assert.True(MenuBarGlass.TransparencyFromPersonalize(1));
        Assert.False(MenuBarGlass.TransparencyFromPersonalize(0));
    }

    [Fact]
    public void MotionSpec_RespectsReducedMotion()
    {
        Assert.Equal(120, MenuBarMotionSpec.EffectiveDurationMs(MenuBarMotionSpec.HoverFadeMs, animationsEnabled: true));
        Assert.Equal(160, MenuBarMotionSpec.EffectiveDurationMs(MenuBarMotionSpec.FlyoutOpenMs, animationsEnabled: true));
        Assert.Equal(0.97, MenuBarMotionSpec.FlyoutInitialScale(animationsEnabled: true));

        Assert.Equal(0, MenuBarMotionSpec.EffectiveDurationMs(MenuBarMotionSpec.HoverFadeMs, animationsEnabled: false));
        Assert.Equal(0, MenuBarMotionSpec.EffectiveDurationMs(MenuBarMotionSpec.FlyoutOpenMs, animationsEnabled: false));
        Assert.Equal(1.0, MenuBarMotionSpec.FlyoutInitialScale(animationsEnabled: false));
    }

    [Fact]
    public void LeftLayoutModel_UsesUsefulPillsAndTruncatesLongAppNames()
    {
        var segments = MenuBarLayoutModel.LeftSegments("AMD Software: Host Application Utility Extra Long", 4, 18, 52);
        Assert.Equal(
            [MenuBarSegmentKind.Start, MenuBarSegmentKind.FrontApp, MenuBarSegmentKind.Apps, MenuBarSegmentKind.Windows, MenuBarSegmentKind.SystemStats],
            segments.Select(s => s.Kind));

        Assert.EndsWith("…", segments[1].Label);
        Assert.True(segments[1].Label.Length <= MenuBarLayoutModel.DefaultAppNameMaxChars);
        Assert.Equal("Uygulamalar", segments[2].Label);
        Assert.Equal("Pencereler (4)", segments[3].Label);
        Assert.Equal("CPU %18 · RAM %52", segments[4].Label);
        Assert.All(segments, s => Assert.False(string.IsNullOrWhiteSpace(s.AutomationName)));

        Assert.Equal("Masaüstü", MenuBarLayoutModel.TruncateAppName("   "));
        Assert.Equal("Masaüstü", MenuBarLayoutModel.TruncateAppName(null));
    }

    [Fact]
    public void MenuBarApps_ExcludesStart_Deduplicates_AndUsesDefaultsOnlyWhenEmpty()
    {
        var pinned = new[]
        {
            new MenuAppEntry("Başlat", "gravitone:start"),
            new MenuAppEntry("Legacy Start", "windock:start"),
            new MenuAppEntry("Chrome", @"C:\Apps\chrome.exe"),
            new MenuAppEntry("Chrome Dup", @"c:/Apps/chrome.exe"),
            new MenuAppEntry("Not Defteri", "shell:AppsFolder\\Notepad"),
        };
        var defaults = new[]
        {
            new MenuAppEntry("Hesap Makinesi", "shell:AppsFolder\\Calc"),
        };

        var list = MenuBarApps.BuildList(pinned, defaults, [@"C:\Apps\chrome.exe"]);
        Assert.Equal(2, list.Count);
        Assert.Equal("Chrome", list[0].Name);
        Assert.True(list[0].Running);
        Assert.Equal("Not Defteri", list[1].Name);
        Assert.False(list[1].Running);

        var fallbackList = MenuBarApps.BuildList([], defaults);
        Assert.Single(fallbackList);
        Assert.Equal("Hesap Makinesi", fallbackList[0].Name);
    }

    [Fact]
    public void MenuBarApps_RespectsMaxItemsCap()
    {
        var many = Enumerable.Range(1, 30)
            .Select(i => new MenuAppEntry($"App {i}", $@"C:\Apps\app{i}.exe"))
            .ToList();

        var capped = MenuBarApps.BuildList(many, maxItems: 12);
        Assert.Equal(12, capped.Count);
    }

    [Fact]
    public void MenuBarWindows_FiltersInvalid_PrioritizesForeground_AndSortsMinimizedLast()
    {
        var input = new[]
        {
            new OpenWindow(0, "bad", "Zero", "Invalid", false, true),
            new OpenWindow(10, "empty", " ", "   ", false, false),
            new OpenWindow(11, "code", "VS Code", "main.cs", Minimized: true, Foreground: false),
            new OpenWindow(12, "chrome", "Chrome", "Belge", Minimized: false, Foreground: false),
            new OpenWindow(13, "terminal", "Terminal", "PowerShell", Minimized: false, Foreground: true),
            new OpenWindow(14, "code", "VS Code", "README.md", Minimized: false, Foreground: false),
        };

        var flat = MenuBarWindows.PrepareFlat(input);
        Assert.Equal(4, flat.Count);
        Assert.Equal(13, flat[0].Handle); // öndeki ilk sırada
        Assert.Equal(11, flat[^1].Handle); // küçültülmüş en sonda

        var groups = MenuBarWindows.PrepareGroups(input);
        Assert.Equal(3, groups.Count);
        Assert.Equal("Terminal", groups[0].AppName); // öndeki pencerenin grubu ilk sırada
        var codeGroup = groups.Single(g => g.AppName == "VS Code");
        Assert.Equal(14, codeGroup.Windows[0].Handle); // grup içinde küçültülmemiş olan önce
        Assert.Equal(11, codeGroup.Windows[1].Handle);
    }

    [Fact]
    public void MenuBarWindowMenu_BuildsWindowAndDesktopActions()
    {
        var normal = MenuBarWindowMenu.For("Not Defteri", isDesktop: false, isZoomed: false, hasWindow: true);
        Assert.Contains(normal, i => i.Kind == MenuBarWindowActionKind.Minimize && i.Text == "Küçült");
        Assert.Contains(normal, i => i.Kind == MenuBarWindowActionKind.ToggleMaximize && i.Text == "Büyüt");
        Assert.Contains(normal, i => i.Kind == MenuBarWindowActionKind.CloseWindow && i.IsDestructive);
        Assert.Contains(normal, i => i.Kind == MenuBarWindowActionKind.About);

        var zoomed = MenuBarWindowMenu.For("Not Defteri", isDesktop: false, isZoomed: true, hasWindow: true);
        Assert.Contains(zoomed, i => i.Kind == MenuBarWindowActionKind.ToggleMaximize && i.Text == "Önceki boyuta döndür");

        var desktop = MenuBarWindowMenu.For("Dosya Gezgini", isDesktop: true, isZoomed: false, hasWindow: false);
        Assert.Contains(desktop, i => i.Kind == MenuBarWindowActionKind.OpenExplorer);
        Assert.Contains(desktop, i => i.Kind == MenuBarWindowActionKind.OpenTaskManager);
        Assert.DoesNotContain(desktop, i => i.Kind == MenuBarWindowActionKind.Minimize);
    }

    [Fact]
    public void SystemMetricsPolicy_EnforcesMinTwoSeconds_AndStopsWhenHiddenOrPaused()
    {
        Assert.Equal(2000, SystemMetricsPolicy.MinSampleIntervalMs);

        // Görünürken ilk örnekleme
        Assert.True(SystemMetricsPolicy.ShouldSample(anyBarVisible: true, paused: false, nowMs: 5000, lastSampleMs: long.MinValue));

        // 2 sn dolmadan örnekleme yapılmaz
        Assert.False(SystemMetricsPolicy.ShouldSample(anyBarVisible: true, paused: false, nowMs: 6000, lastSampleMs: 5000));
        Assert.False(SystemMetricsPolicy.ShouldSample(anyBarVisible: true, paused: false, nowMs: 6999, lastSampleMs: 5000));

        // 2000 ms ve sonrasında yeniden örneklenir
        Assert.True(SystemMetricsPolicy.ShouldSample(anyBarVisible: true, paused: false, nowMs: 7000, lastSampleMs: 5000));

        // Çubuk gizliyken (tam ekran) veya duraklatılmışken asla örneklenmez
        Assert.False(SystemMetricsPolicy.ShouldSample(anyBarVisible: false, paused: false, nowMs: 20000, lastSampleMs: long.MinValue));
        Assert.False(SystemMetricsPolicy.ShouldSample(anyBarVisible: true, paused: true, nowMs: 20000, lastSampleMs: 5000));

        // Saat geriye/tutarsız geldiyse örneklenmez
        Assert.False(SystemMetricsPolicy.ShouldSample(anyBarVisible: true, paused: false, nowMs: 4000, lastSampleMs: 5000));
    }

    [Fact]
    public void MenuBarStatsText_FormatsValuesClampedAndWithRamBreakdown()
    {
        Assert.Equal("CPU — · RAM —", MenuBarStatsText.FormatPill(null, null));
        Assert.Equal("CPU — · RAM %42", MenuBarStatsText.FormatPill(null, 42));
        Assert.Equal("CPU %100 · RAM %0", MenuBarStatsText.FormatPill(145, -4));
        Assert.Equal("CPU %14 · RAM %63", MenuBarStatsText.FormatPill(14, 63));

        string tip = MenuBarStatsText.FormatTooltip(14, 50, 16UL * 1024 * 1024 * 1024, 32UL * 1024 * 1024 * 1024);
        Assert.Contains("CPU: %14", tip);
        Assert.Contains("RAM: %50", tip);
        Assert.Contains("16,0 / 32,0 GB", tip);
    }

    [Fact]
    public void MenuBarWindowSource_PreservesGlassWindowAndRemovesGenericMenus()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "src", "KutiDock.Mac"))) dir = dir.Parent;
        Assert.NotNull(dir);

        string bar = File.ReadAllText(Path.Combine(dir!.FullName, "src", "KutiDock.Mac", "UI", "MenuBarWindow.cs"));
        string bars = File.ReadAllText(Path.Combine(dir.FullName, "src", "KutiDock.Mac", "UI", "MenuBars.cs"));
        string status = File.ReadAllText(Path.Combine(dir.FullName, "src", "KutiDock.Mac", "Core", "SystemStatus.cs"));

        Assert.Contains("MenuBarGlass", bar);
        Assert.Contains("_topHairline", bar);
        Assert.Contains("_bottomHairline", bar);
        Assert.Contains("Uygulamalar", bar);
        Assert.Contains("Pencereler", bar);
        Assert.Contains("AutomationProperties.SetName", bar);
        Assert.DoesNotContain("_menuPanel", bar);
        Assert.DoesNotContain("ShowMenus", bars);
        Assert.Contains("SystemMetricsPolicy.ShouldSample", status);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MenuBarGlass_PopupSlideFillStops_CompositeAcrylicTintAndPreserveOpaque(bool dark)
    {
        var trans = MenuBarGlass.For(dark, transparencyEnabled: true);
        Assert.Equal(trans.PopupFillStops.Length, trans.PopupSlideFillStops.Length);
        uint tintAlpha = trans.PopupAcrylicTintAbgr >> 24;
        for (int i = 0; i < trans.PopupSlideFillStops.Length; i++)
        {
            Assert.Equal(trans.PopupFillStops[i].Offset, trans.PopupSlideFillStops[i].Offset);
            Assert.True((trans.PopupSlideFillStops[i].Argb >> 24) >= tintAlpha);
        }

        var opaque = MenuBarGlass.For(dark, transparencyEnabled: false);
        Assert.Equal(opaque.PopupFillStops, opaque.PopupSlideFillStops);
    }

    [Fact]
    public void MenuBarApps_SkipsBlankTargets_DerivesMissingNames_AndMatchesSlashes()
    {
        var list = MenuBarApps.BuildList(
        [
            new MenuAppEntry("Boş", "   "),
            new MenuAppEntry("", @"C:\Tools\MyTool.exe"),
            new MenuAppEntry("Aynı Yol", "c:/tools/mytool.exe"),
        ],
        runningTargets: [@"C:\Tools\MYTOOL.exe"]);

        Assert.Single(list);
        Assert.Equal("MyTool", list[0].Name);
        Assert.True(list[0].Running);
    }

    [Fact]
    public void ControlPanelAndFlyoutSource_UseLiquidGlassAndReducedMotion()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "src", "KutiDock.Mac"))) dir = dir.Parent;
        Assert.NotNull(dir);

        string cp = File.ReadAllText(Path.Combine(dir!.FullName, "src", "KutiDock.Mac", "UI", "ControlPanelWindow.cs"));
        string flyout = File.ReadAllText(Path.Combine(dir.FullName, "src", "KutiDock.Mac", "UI", "GlassFlyoutWindow.cs"));
        string theme = File.ReadAllText(Path.Combine(dir.FullName, "src", "KutiDock.Mac", "UI", "MenuBarGlassTheme.cs"));

        Assert.Contains("GlassPlate", cp);
        Assert.Contains("ControlPanelCornerRadius", cp);
        Assert.Contains("GlassPlate", flyout);
        Assert.Contains("FlyoutCornerRadius", flyout);
        Assert.Contains("ClientAreaAnimation", theme);
        Assert.Contains("AutomationProperties.SetName", cp);
        Assert.Contains("AutomationProperties.SetName", flyout);
        Assert.DoesNotContain("ContextMenu", cp);
    }
}
