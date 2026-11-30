namespace KutiDock.Core;

/// <summary>Dört kanallı renk değeri (kırmızı, yeşil, mavi, saydamlık).</summary>
public readonly record struct Rgba(byte R, byte G, byte B, byte A);

/// <summary>Seçili açık/koyu kip için Apple tarzı cam malzeme parametreleri.</summary>
public sealed record GlassSpec(
    bool Dark,
    Rgba Tint,
    double SpecularTop,
    double SpecularBottom,
    double Highlight,
    double HighlightEnd,
    double Hairline,
    double Shade,
    double ShadeStart,
    double GrainOpacity,
    int GrainTileSize,
    double TileTop,
    double TileBottom,
    double TileHoverBoost,
    double TileBorderTop,
    double TileBorderBottom);

/// <summary>
/// 1.7.3: "Cam" stili için saf malzeme sabitleri ve hesapları (WPF bağımlılığı yoktur).
/// </summary>
public static class GlassMaterial
{
    /// <summary>Koyu kiple uyumlu akrilik cam renk tonu (#5C1C1C1E, %36 saydamlık).</summary>
    public static readonly Rgba DarkTint = new(28, 28, 30, 0x5C);

    /// <summary>Açık kiple uyumlu akrilik cam renk tonu (#66F6F6F8, %40 saydamlık).</summary>
    public static readonly Rgba LightTint = new(246, 246, 248, 0x66);

    // Üstten alta yüzey parlaklık geçişi (beyaz)
    public const double DarkSpecularTop = 0.10;
    public const double DarkSpecularBottom = 0.02;
    public const double LightSpecularTop = 0.30;
    public const double LightSpecularBottom = 0.08;

    // İç kenar üst parlama çizgisi (yüksekliğin %45'ine kadar söner)
    public const double DarkHighlight = 0.38;
    public const double LightHighlight = 0.70;
    public const double HighlightEnd = 0.45;

    // Dış ince siyah çerçeve çizgisi
    public const double DarkHairline = 0.28;
    public const double LightHairline = 0.12;

    // Pencere bölgesi dışına gölge çizilemediği için en alttaki %30'luk yumuşak iç derinlik gölgesi
    public const double DarkShade = 0.10;
    public const double LightShade = 0.04;
    public const double ShadeStart = 0.70;

    // Şerit bantlaşmasını kıran mikro gren dokusu
    public const double GrainOpacity = 0.035;
    public const int GrainSize = 64;
    public const int GrainSeed = 7;

    // Cam üstündeki widget hapları (aynı malzeme ailesi)
    public const double DarkTileTop = 0.10;
    public const double DarkTileBottom = 0.04;
    public const double LightTileTop = 0.35;
    public const double LightTileBottom = 0.15;
    public const double TileHoverBoost = 0.06;
    public const double DarkTileBorderTop = 0.22;
    public const double DarkTileBorderBottom = 0.04;
    public const double LightTileBorderTop = 0.60;
    public const double LightTileBorderBottom = 0.15;

    /// <summary>Windows SetWindowCompositionAttribute API'sinin beklediği AABBGGRR biçiminde paketlenmiş renk.</summary>
    public static int AccentGradientColor(Rgba tint) =>
        unchecked((int)(((uint)tint.A << 24) | ((uint)tint.B << 16) | ((uint)tint.G << 8) | tint.R));

    /// <summary>Koyu veya açık sistem temasına göre tam cam malzeme tanımını döndürür.</summary>
    public static GlassSpec For(bool dark) => dark
        ? new GlassSpec(
            Dark: true,
            Tint: DarkTint,
            SpecularTop: DarkSpecularTop,
            SpecularBottom: DarkSpecularBottom,
            Highlight: DarkHighlight,
            HighlightEnd: HighlightEnd,
            Hairline: DarkHairline,
            Shade: DarkShade,
            ShadeStart: ShadeStart,
            GrainOpacity: GrainOpacity,
            GrainTileSize: GrainSize,
            TileTop: DarkTileTop,
            TileBottom: DarkTileBottom,
            TileHoverBoost: TileHoverBoost,
            TileBorderTop: DarkTileBorderTop,
            TileBorderBottom: DarkTileBorderBottom)
        : new GlassSpec(
            Dark: false,
            Tint: LightTint,
            SpecularTop: LightSpecularTop,
            SpecularBottom: LightSpecularBottom,
            Highlight: LightHighlight,
            HighlightEnd: HighlightEnd,
            Hairline: LightHairline,
            Shade: LightShade,
            ShadeStart: ShadeStart,
            GrainOpacity: GrainOpacity,
            GrainTileSize: GrainSize,
            TileTop: LightTileTop,
            TileBottom: LightTileBottom,
            TileHoverBoost: TileHoverBoost,
            TileBorderTop: LightTileBorderTop,
            TileBorderBottom: LightTileBorderBottom);

    /// <summary>
    /// Belirlenimci xorshift üreteciyle 128 merkezli ±40 üçgensel dağılımlı (iki tekdüze ortalaması) parlaklık greni üretir.
    /// </summary>
    public static byte[] Grain(int size, int seed)
    {
        if (size <= 0) return [];
        var data = new byte[size * size];
        uint state = (uint)seed;
        if (state == 0) state = 0x9E3779B9u;

        // Küçük tohum farklarında bile ilk piksellerin ayrışması için kısa ısınma turu
        for (int i = 0; i < 3; i++) state = NextXorshift(state);

        for (int i = 0; i < data.Length; i++)
        {
            state = NextXorshift(state);
            double u1 = (state >> 8) / 16777216.0;
            state = NextXorshift(state);
            double u2 = (state >> 8) / 16777216.0;
            // İki [0,1) tekdüze örneğin toplamı - 1 → [-1, 1) aralığında 0 merkezli üçgensel dağılım
            int value = (int)Math.Round(128.0 + (u1 + u2 - 1.0) * 40.0);
            data[i] = (byte)Math.Clamp(value, 0, 255);
        }
        return data;
    }

    static uint NextXorshift(uint x)
    {
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        return x;
    }

    /// <summary>
    /// Kayıt defterindeki SystemUsesLightTheme değerinden koyu tema kararını çıkarır (yalnızca int 1 ise açık).
    /// </summary>
    public static bool DarkFromRegistryValue(object? systemUsesLightTheme) =>
        systemUsesLightTheme is not int v || v != 1;
}
