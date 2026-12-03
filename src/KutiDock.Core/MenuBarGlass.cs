namespace KutiDock.Core;

/// <summary>Menü çubuğu hap (pill) kontrolünün etkileşim durumu.</summary>
public enum MenuBarPillState
{
    Idle,
    Hover,
    Active,
}

/// <summary>
/// 1.7.9: Menü çubuğu ve açılır listeler için hafif Apple Liquid Glass hareket sabitleri.
/// Azaltılmış hareket etkinken (ClientAreaAnimation = false) süreler sıfırlanır ve başlangıç ölçeği 1,0 olur.
/// </summary>
public static class MenuBarMotionSpec
{
    public const int HoverFadeMs = 120;
    public const int FlyoutOpenMs = 160;
    public const double FlyoutStartScale = 0.97;

    /// <summary>Hareket ayarına göre etkin animasyon süresi (ms).</summary>
    public static int EffectiveDurationMs(int baseMs, bool animationsEnabled) =>
        animationsEnabled ? Math.Max(0, baseMs) : 0;

    /// <summary>Açılır liste açılış başlangıç ölçeği (animasyon kapalıysa doğrudan 1,0).</summary>
    public static double FlyoutInitialScale(bool animationsEnabled) =>
        animationsEnabled ? FlyoutStartScale : 1.0;
}

/// <summary>
/// 1.7.9: Üst menü çubuğu, hap kontroller, açılır listeler ve Denetim Merkezi için Apple Liquid Glass belirtimi.
/// </summary>
public sealed record MenuBarGlassSpec(
    bool Dark,
    bool Acrylic,
    uint DwmBackdropTintArgb,
    uint FallbackAcrylicTintAbgr,
    uint GlassTintArgb,
    (double Offset, uint Argb)[] BarFillStops,
    uint OpaqueFillArgb,
    uint TopHairlineArgb,
    uint BottomHairlineArgb,
    uint PillFillArgb,
    uint PillHoverArgb,
    uint PillActiveArgb,
    uint PillBorderArgb,
    uint PillHoverBorderArgb,
    uint PillActiveBorderArgb,
    uint FgArgb,
    uint FgSecondaryArgb,
    uint FgMutedArgb,
    uint AccentArgb,
    uint FocusRingArgb,
    uint PopupAcrylicTintAbgr,
    (double Offset, uint Argb)[] PopupFillStops,
    (double Offset, uint Argb)[] PopupSlideFillStops,
    uint PopupOpaqueFillArgb,
    uint PopupBorderArgb,
    uint PopupRimTopArgb,
    uint PopupRimBottomArgb,
    uint PopupTileFillArgb,
    uint PopupTileHoverArgb,
    uint PopupRowHoverArgb,
    uint PopupRowActiveArgb,
    uint SliderTrackArgb,
    uint SwitchOffTrackArgb,
    uint SwitchOnTrackArgb);

/// <summary>
/// 1.7.9: Üst menü çubuğu Liquid Glass renk/tipografi tokenları, kayıt defteri okuyucuları ve WCAG kontrast modelleri.
/// </summary>
public static class MenuBarGlass
{
    public const double BarHeightDip = 26.0;
    public const double FlyoutCornerRadius = 12.0;
    public const double ControlPanelCornerRadius = 16.0;
    public const double MenuFontSize = 13.0;
    public const double LabelFontSize = 12.0;
    public const string FontFamilyName = "Segoe UI Variable Text, Segoe UI";
    public const uint AccentRgb = 0xFF0A84FFu;

    /// <summary>Sistem koyu kipi ve saydamlık ayarı için Liquid Glass belirtimini üretir.</summary>
    public static MenuBarGlassSpec For(bool dark, bool transparencyEnabled)
    {
        if (dark)
        {
            uint opaqueBar = 0xFF161922u;
            uint opaquePopup = 0xFF1A1D26u;
            uint popupTintAbgr = DockMaterial.ToAbgr(0xD4, 20, 24, 34);
            var barStops = transparencyEnabled
                ? new[] { (0.00, 0x16FFFFFFu), (0.35, 0x1A0E1118u), (1.00, 0x1C0A162Bu) }
                : new[] { (0.00, opaqueBar), (1.00, opaqueBar) };
            var popupStops = transparencyEnabled
                ? new[] { (0.00, 0x18FFFFFFu), (0.40, 0x160E1118u), (1.00, 0x140A84FFu) }
                : new[] { (0.00, opaquePopup), (1.00, opaquePopup) };
            var popupSlideStops = transparencyEnabled
                ? CompositeStopsOverTint(popupStops, AbgrToArgb(popupTintAbgr))
                : popupStops;

            return new MenuBarGlassSpec(
                Dark: true,
                Acrylic: transparencyEnabled,
                DwmBackdropTintArgb: transparencyEnabled ? 0xB3202228u : 0u,
                FallbackAcrylicTintAbgr: transparencyEnabled ? DockMaterial.ToAbgr(0xCE, 14, 17, 24) : 0u,
                GlassTintArgb: transparencyEnabled ? 0x5E0E1118u : opaqueBar,
                BarFillStops: barStops,
                OpaqueFillArgb: opaqueBar,
                TopHairlineArgb: 0x42FFFFFFu,
                BottomHairlineArgb: 0x24FFFFFFu,
                PillFillArgb: 0x3807090Eu,
                PillHoverArgb: 0x0EFFFFFFu,
                PillActiveArgb: 0x330A84FFu,
                PillBorderArgb: 0x20FFFFFFu,
                PillHoverBorderArgb: 0x44FFFFFFu,
                PillActiveBorderArgb: 0xCC0A84FFu,
                FgArgb: 0xFFFFFFFFu,
                FgSecondaryArgb: 0xEBFFFFFFu,
                FgMutedArgb: 0xD9FFFFFFu,
                AccentArgb: AccentRgb,
                FocusRingArgb: AccentRgb,
                PopupAcrylicTintAbgr: transparencyEnabled ? popupTintAbgr : 0u,
                PopupFillStops: popupStops,
                PopupSlideFillStops: popupSlideStops,
                PopupOpaqueFillArgb: opaquePopup,
                PopupBorderArgb: 0x38FFFFFFu,
                PopupRimTopArgb: 0x70FFFFFFu,
                PopupRimBottomArgb: 0x1CFFFFFFu,
                PopupTileFillArgb: 0x2E07090Eu,
                PopupTileHoverArgb: 0x12FFFFFFu,
                PopupRowHoverArgb: 0x12FFFFFFu,
                PopupRowActiveArgb: 0x330A84FFu,
                SliderTrackArgb: 0x36FFFFFFu,
                SwitchOffTrackArgb: 0x4D787880u,
                SwitchOnTrackArgb: AccentRgb);
        }
        else
        {
            uint opaqueBar = 0xFFF2F4F8u;
            uint opaquePopup = 0xFFF4F6FAu;
            uint popupTintAbgr = DockMaterial.ToAbgr(0xCC, 245, 247, 250);
            var barStops = transparencyEnabled
                ? new[] { (0.00, 0x59FFFFFFu), (0.35, 0x24F5F7FAu), (1.00, 0x160A84FFu) }
                : new[] { (0.00, opaqueBar), (1.00, opaqueBar) };
            var popupStops = transparencyEnabled
                ? new[] { (0.00, 0x66FFFFFFu), (0.40, 0x24F5F7FAu), (1.00, 0x120A84FFu) }
                : new[] { (0.00, opaquePopup), (1.00, opaquePopup) };
            var popupSlideStops = transparencyEnabled
                ? CompositeStopsOverTint(popupStops, AbgrToArgb(popupTintAbgr))
                : popupStops;

            return new MenuBarGlassSpec(
                Dark: false,
                Acrylic: transparencyEnabled,
                DwmBackdropTintArgb: transparencyEnabled ? 0xBFF2F2F5u : 0u,
                FallbackAcrylicTintAbgr: transparencyEnabled ? DockMaterial.ToAbgr(0xD0, 245, 247, 250) : 0u,
                GlassTintArgb: transparencyEnabled ? 0x4AF5F7FAu : opaqueBar,
                BarFillStops: barStops,
                OpaqueFillArgb: opaqueBar,
                TopHairlineArgb: 0xE6FFFFFFu,
                BottomHairlineArgb: 0x99FFFFFFu,
                PillFillArgb: 0x52FFFFFFu,
                PillHoverArgb: 0x80FFFFFFu,
                PillActiveArgb: 0x2B0A84FFu,
                PillBorderArgb: 0x24000000u,
                PillHoverBorderArgb: 0x3D000000u,
                PillActiveBorderArgb: 0xCC0A84FFu,
                FgArgb: 0xFF161618u,
                FgSecondaryArgb: 0xEB161618u,
                FgMutedArgb: 0xD9161618u,
                AccentArgb: AccentRgb,
                FocusRingArgb: AccentRgb,
                PopupAcrylicTintAbgr: transparencyEnabled ? popupTintAbgr : 0u,
                PopupFillStops: popupStops,
                PopupSlideFillStops: popupSlideStops,
                PopupOpaqueFillArgb: opaquePopup,
                PopupBorderArgb: 0x26000000u,
                PopupRimTopArgb: 0xE6FFFFFFu,
                PopupRimBottomArgb: 0x40FFFFFFu,
                PopupTileFillArgb: 0x59FFFFFFu,
                PopupTileHoverArgb: 0x88FFFFFFu,
                PopupRowHoverArgb: 0x66FFFFFFu,
                PopupRowActiveArgb: 0x2B0A84FFu,
                SliderTrackArgb: 0x24000000u,
                SwitchOffTrackArgb: 0x3D787880u,
                SwitchOnTrackArgb: AccentRgb);
        }
    }

    /// <summary>
    /// En kötü masaüstü zemini (koyuda beyaz, açıkta siyah) üzerine DWM akrilik + alt cam tonu +
    /// çubuk orta gradyanı bindirildiğinde elde edilen muhafazakâr metin arka planı.
    /// </summary>
    public static uint WorstCaseBarBackground(bool dark, bool transparencyEnabled = true)
    {
        var s = For(dark, transparencyEnabled);
        if (!transparencyEnabled) return s.OpaqueFillArgb;
        uint backdrop = dark ? 0xFFFFFFFFu : 0xFF000000u;
        uint bg = DockMaterial.Over(s.DwmBackdropTintArgb, backdrop);
        bg = DockMaterial.Over(s.GlassTintArgb, bg);
        return DockMaterial.Over(SampleGradient(s.BarFillStops, 0.50), bg);
    }

    /// <summary>En kötü zemin üzerinde bir hap kontrolünün (boşta/üzerinde/etkin) birleşik arka planı.</summary>
    public static uint WorstCasePillBackground(bool dark, MenuBarPillState state, bool transparencyEnabled = true)
    {
        var s = For(dark, transparencyEnabled);
        uint bar = WorstCaseBarBackground(dark, transparencyEnabled);
        uint idle = DockMaterial.Over(s.PillFillArgb, bar);
        return state switch
        {
            MenuBarPillState.Hover => DockMaterial.Over(s.PillHoverArgb, idle),
            MenuBarPillState.Active => DockMaterial.Over(s.PillActiveArgb, idle),
            _ => idle,
        };
    }

    /// <summary>Açılır liste veya Denetim Merkezi arka planının en kötü zemin üzerindeki birleşik rengi.</summary>
    public static uint WorstCasePopupBackground(bool dark, bool transparencyEnabled = true)
    {
        var s = For(dark, transparencyEnabled);
        if (!transparencyEnabled) return s.PopupOpaqueFillArgb;
        uint backdrop = dark ? 0xFFFFFFFFu : 0xFF000000u;
        uint bg = DockMaterial.Over(AbgrToArgb(s.PopupAcrylicTintAbgr), backdrop);
        return DockMaterial.Over(SampleGradient(s.PopupFillStops, 0.45), bg);
    }

    /// <summary>Kayıt defterindeki SystemUsesLightTheme (yoksa AppsUseLightTheme) değerinden koyu tema kararı.</summary>
    public static bool DarkFromPersonalize(object? systemUsesLightTheme, object? appsUseLightTheme = null) =>
        DockMaterial.DarkFromRegistryValue(systemUsesLightTheme ?? appsUseLightTheme);

    /// <summary>Kayıt defterindeki EnableTransparency değerinden saydamlık kararı.</summary>
    public static bool TransparencyFromPersonalize(object? enableTransparency) =>
        DockMaterial.TransparencyFromRegistryValue(enableTransparency);

    static (double Offset, uint Argb)[] CompositeStopsOverTint((double Offset, uint Argb)[] stops, uint tintArgb)
    {
        var result = new (double Offset, uint Argb)[stops.Length];
        for (int i = 0; i < stops.Length; i++)
            result[i] = (stops[i].Offset, DockMaterial.OverArgb(stops[i].Argb, tintArgb));
        return result;
    }

    static uint AbgrToArgb(uint abgr) =>
        (abgr & 0xFF00FF00u) | ((abgr & 0x00FF0000u) >> 16) | ((abgr & 0x000000FFu) << 16);

    static uint SampleGradient((double Offset, uint Argb)[] stops, double offset)
    {
        if (stops.Length == 0) return 0u;
        if (offset <= stops[0].Offset || stops.Length == 1) return stops[0].Argb;
        for (int i = 1; i < stops.Length; i++)
        {
            if (offset <= stops[i].Offset)
            {
                double span = stops[i].Offset - stops[i - 1].Offset;
                double t = span <= 0 ? 0 : (offset - stops[i - 1].Offset) / span;
                uint a0 = stops[i - 1].Argb, a1 = stops[i].Argb;
                byte Lerp(int shift)
                {
                    double c0 = (a0 >> shift) & 0xFF;
                    double c1 = (a1 >> shift) & 0xFF;
                    return (byte)Math.Clamp(Math.Round(c0 + (c1 - c0) * t), 0, 255);
                }
                return ((uint)Lerp(24) << 24) | ((uint)Lerp(16) << 16) | ((uint)Lerp(8) << 8) | Lerp(0);
            }
        }
        return stops[^1].Argb;
    }
}
