namespace KutiDock.Core;

/// <summary>
/// 1.7.8 ("Cam"): Apple Liquid Glass ("regular") esinli malzeme belirtimi
/// (gerçek sistem akriliği + dikey parlama/yansıma gradyanı + 3 duraklı kenar parlaması + okunaklı döşemeler).
/// </summary>
public sealed record DockMaterialSpec(
    bool Acrylic,
    uint AcrylicTintAbgr,
    (double Offset, uint Argb)[] PlateFillStops,
    uint HairlineArgb,
    (double Offset, uint Argb)[] RimStops,
    uint TileFillArgb,
    uint TileHoverArgb,
    uint FgArgb,
    uint FgDimArgb,
    uint TrackArgb)
{
    public uint RimTopArgb => RimStops.Length > 0 ? RimStops[0].Argb : 0u;
    public uint RimBottomArgb => RimStops.Length > 0 ? RimStops[^1].Argb : 0u;
}

/// <summary>
/// 1.7.8 ("Cam"): sistem koyu/açık kipi ve saydamlık ayarına göre malzeme renklerini üretir.
/// </summary>
public static class DockMaterial
{
    /// <summary>ARGB baytlarını Win32 ACCENT_POLICY.GradientColor için ABGR biçimine (0xAABBGGRR) paketler.</summary>
    public static uint ToAbgr(byte a, byte r, byte g, byte b) =>
        ((uint)a << 24) | ((uint)b << 16) | ((uint)g << 8) | r;

    /// <summary>Saydamlık kapalıyken plaka ve taşma açılır penceresi için opak dolgu rengi (ARGB).</summary>
    public static uint PopupFillArgb(bool dark) => dark ? 0xFF1C1E24u : 0xFFEEF0F4u;

    /// <summary>Verilen sistem koyu kipi ve saydamlık ayarı için malzeme belirtimini döndürür.</summary>
    public static DockMaterialSpec For(bool dark, bool transparencyEnabled)
    {
        uint acrylicTint = dark
            ? ToAbgr(0xC2, 20, 24, 34)
            : ToAbgr(0xCC, 246, 247, 250);

        (double Offset, uint Argb)[] plateStops = transparencyEnabled
            ? (dark
                ? new[] { (0.00, 0x14FFFFFFu), (0.45, 0x00FFFFFFu), (1.00, 0x140A84FFu) }
                : new[] { (0.00, 0x73FFFFFFu), (0.45, 0x00FFFFFFu), (1.00, 0x100A84FFu) })
            : new[] { (0.00, PopupFillArgb(dark)), (1.00, PopupFillArgb(dark)) };

        return dark
            ? new DockMaterialSpec(
                Acrylic: transparencyEnabled,
                AcrylicTintAbgr: transparencyEnabled ? acrylicTint : 0u,
                PlateFillStops: plateStops,
                HairlineArgb: 0x66000000u,
                RimStops: new[] { (0.00, 0x80FFFFFFu), (0.35, 0x2AFFFFFFu), (1.00, 0x1AFFFFFFu) },
                TileFillArgb: 0x26000000u,
                TileHoverArgb: 0x1FFFFFFFu,
                FgArgb: 0xFFFFFFFFu,
                FgDimArgb: 0xCCFFFFFFu,
                TrackArgb: 0x40FFFFFFu)
            : new DockMaterialSpec(
                Acrylic: transparencyEnabled,
                AcrylicTintAbgr: transparencyEnabled ? acrylicTint : 0u,
                PlateFillStops: plateStops,
                HairlineArgb: 0x22000000u,
                RimStops: new[] { (0.00, 0xE6FFFFFFu), (0.35, 0x66FFFFFFu), (1.00, 0x40FFFFFFu) },
                TileFillArgb: 0x0F000000u,
                TileHoverArgb: 0x1A000000u,
                FgArgb: 0xFF1C1C1Eu,
                FgDimArgb: 0xCC1C1C1Eu,
                TrackArgb: 0x24000000u);
    }

    /// <summary>WCAG 2.x göreli parlaklık (0 siyah .. 1 beyaz).</summary>
    public static double RelativeLuminance(uint rgb)
    {
        static double Lin(byte c)
        {
            double s = c / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        double r = Lin((byte)(rgb >> 16));
        double g = Lin((byte)(rgb >> 8));
        double b = Lin((byte)rgb);
        return 0.2126 * r + 0.7152 * g + 0.0722 * b;
    }

    /// <summary>Yarı saydam ARGB rengini başka bir ARGB renginin üzerine Porter-Duff SourceOver ile bindirir (çıktı alfası korunur).</summary>
    public static uint OverArgb(uint fgArgb, uint bgArgb)
    {
        double af = ((fgArgb >> 24) & 0xFF) / 255.0;
        double ab = ((bgArgb >> 24) & 0xFF) / 255.0;
        double aOut = af + ab * (1.0 - af);
        if (aOut <= 0) return 0u;
        byte Blend(int shift)
        {
            double cf = (fgArgb >> shift) & 0xFF;
            double cb = (bgArgb >> shift) & 0xFF;
            double c = (cf * af + cb * ab * (1.0 - af)) / aOut;
            return (byte)Math.Clamp(Math.Round(c), 0, 255);
        }
        byte a = (byte)Math.Clamp(Math.Round(aOut * 255.0), 0, 255);
        return ((uint)a << 24) | ((uint)Blend(16) << 16) | ((uint)Blend(8) << 8) | Blend(0);
    }

    /// <summary>
    /// Kayma sırasında DWM akriliği geçici kapatıldığında WPF plaka dolgusunun akrilik tonuyla aynı görünümü ve
    /// yarı saydamlığı koruması için akrilik tonu ile plaka gradyanını birleştirir.
    /// </summary>
    public static (double Offset, uint Argb)[] SlidePlateFillStops(DockMaterialSpec spec)
    {
        if (!spec.Acrylic || (spec.AcrylicTintAbgr >> 24) == 0) return spec.PlateFillStops;
        uint tintArgb = AbgrToArgb(spec.AcrylicTintAbgr);
        var stops = new (double Offset, uint Argb)[spec.PlateFillStops.Length];
        for (int i = 0; i < stops.Length; i++)
        {
            var (offset, argb) = spec.PlateFillStops[i];
            stops[i] = (offset, OverArgb(argb, tintArgb));
        }
        return stops;
    }

    /// <summary>Yarı saydam ARGB rengini opak RGB arka planın üzerine Porter-Duff SourceOver ile bindirir.</summary>
    public static uint Over(uint fgArgb, uint bgRgb) =>
        OverArgb(fgArgb, 0xFF000000u | (bgRgb & 0x00FFFFFFu));

    /// <summary>İki RGB rengi arasındaki WCAG kontrast oranı (1 .. 21).</summary>
    public static double Contrast(uint fgRgb, uint bgRgb)
    {
        double l1 = RelativeLuminance(fgRgb);
        double l2 = RelativeLuminance(bgRgb);
        double hi = Math.Max(l1, l2), lo = Math.Min(l1, l2);
        return (hi + 0.05) / (lo + 0.05);
    }

    /// <summary>
    /// En kötü arka plan (koyu tema için beyaz, açık tema için siyah) üzerine akrilik tonu, ardından döşeme dolgusu ve
    /// %30 yükseklikteki plaka gradyanı bindirildiğinde elde edilen muhafazakâr metin arka planı.
    /// </summary>
    public static uint WorstCaseTextBackground(bool dark)
    {
        var spec = For(dark, transparencyEnabled: true);
        uint backdrop = dark ? 0xFFFFFFFFu : 0xFF000000u;
        uint bg = Over(AbgrToArgb(spec.AcrylicTintAbgr), backdrop);
        bg = Over(spec.TileFillArgb, bg);
        return Over(SampleGradient(spec.PlateFillStops, 0.30), bg);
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

    /// <summary>Kayıt defterindeki SystemUsesLightTheme değerinden koyu tema kararını okur (yalnızca int 1 ise açık).</summary>
    public static bool DarkFromRegistryValue(object? v) => v is not int i || i != 1;

    /// <summary>Kayıt defterindeki EnableTransparency değerinden saydamlık kararını okur (eksikse true).</summary>
    public static bool TransparencyFromRegistryValue(object? v) => v is not int i || i != 0;
}
