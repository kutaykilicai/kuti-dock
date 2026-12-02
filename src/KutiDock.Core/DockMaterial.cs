namespace KutiDock.Core;

/// <summary>
/// 1.7.5 ("Cam"): okunabilir Apple Regular malzemesi belirtimi (yerel akrilik + tek ton + ince kenar parlaması).
/// </summary>
public sealed record DockMaterialSpec(
    bool Acrylic,
    uint AcrylicTintAbgr,
    uint PlateFillArgb,
    uint HairlineArgb,
    uint RimTopArgb,
    uint RimBottomArgb,
    uint TileFillArgb,
    uint TileHoverArgb,
    uint FgArgb,
    uint FgDimArgb,
    uint TrackArgb);

/// <summary>
/// 1.7.5 ("Cam"): sistem koyu/açık kipi ve saydamlık ayarına göre malzeme renklerini üretir.
/// </summary>
public static class DockMaterial
{
    /// <summary>ARGB baytlarını Win32 ACCENT_POLICY.GradientColor için ABGR biçimine (0xAABBGGRR) paketler.</summary>
    public static uint ToAbgr(byte a, byte r, byte g, byte b) =>
        ((uint)a << 24) | ((uint)b << 16) | ((uint)g << 8) | r;

    /// <summary>Verilen sistem koyu kipi ve saydamlık ayarı için malzeme belirtimini döndürür.</summary>
    public static DockMaterialSpec For(bool dark, bool transparencyEnabled)
    {
        uint acrylicTint = dark
            ? ToAbgr(0xAD, 30, 30, 32)
            : ToAbgr(0xBF, 246, 246, 248);

        uint plateFill = transparencyEnabled
            ? 0x00000000u
            : (dark ? 0xFF1E1E20u : 0xFFECECEEu);

        return dark
            ? new DockMaterialSpec(
                Acrylic: transparencyEnabled,
                AcrylicTintAbgr: transparencyEnabled ? acrylicTint : 0u,
                PlateFillArgb: plateFill,
                HairlineArgb: 0x59000000u,
                RimTopArgb: 0x2EFFFFFFu,
                RimBottomArgb: 0x0AFFFFFFu,
                TileFillArgb: 0x12FFFFFFu,
                TileHoverArgb: 0x1FFFFFFFu,
                FgArgb: 0xFFF5F5F7u,
                FgDimArgb: 0x99F5F5F7u,
                TrackArgb: 0x33FFFFFFu)
            : new DockMaterialSpec(
                Acrylic: transparencyEnabled,
                AcrylicTintAbgr: transparencyEnabled ? acrylicTint : 0u,
                PlateFillArgb: plateFill,
                HairlineArgb: 0x1A000000u,
                RimTopArgb: 0x8CFFFFFFu,
                RimBottomArgb: 0x26FFFFFFu,
                TileFillArgb: 0x0D000000u,
                TileHoverArgb: 0x17000000u,
                FgArgb: 0xFF1C1C1Eu,
                FgDimArgb: 0x991C1C1Eu,
                TrackArgb: 0x1F000000u);
    }

    /// <summary>Kayıt defterindeki SystemUsesLightTheme değerinden koyu tema kararını okur (yalnızca int 1 ise açık).</summary>
    public static bool DarkFromRegistryValue(object? v) => v is not int i || i != 1;

    /// <summary>Kayıt defterindeki EnableTransparency değerinden saydamlık kararını okur (eksikse true).</summary>
    public static bool TransparencyFromRegistryValue(object? v) => v is not int i || i != 0;
}
