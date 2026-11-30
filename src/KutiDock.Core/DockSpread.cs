namespace KutiDock.Core;

/// <summary>
/// macOS Dock komşu yayılması: büyüyen simge yanındaki simgeleri iterek yer açar;
/// Nexus Dock "IconShift" ve Windhawk "SpacingFactor %50" ile aynı davranış.
/// </summary>
public static class DockSpread
{
    /// <summary>Klasik dock yayılma katsayısı (Nexus IconShift / Windhawk SpacingFactor %50).</summary>
    public const double Classic = 0.5;

    /// <summary>
    /// Her simgenin eksen boyunca kayma miktarını hesaplar. Büyüyen simge merkezde durur (G/2 kaydırma),
    /// solundakiler sola, sağındakiler sağa açılır; büyüme iki yana eşit dağıtılır (plaka büyümez).
    /// <para>
    /// G = Σ(s_j - 1); offset_i = factor * pitch * (Σ_{j &lt; i}(s_j - 1) + (s_i - 1)/2 - G/2).
    /// Tüm ölçekler 1 → tüm ofsetler 0.
    /// </para>
    /// </summary>
    /// <param name="scales">Her simgenin anlık ölçeği (1 = normal boyut).</param>
    /// <param name="pitch">Simge adımı (DIP; slot merkezleri arası nominal mesafe).</param>
    /// <param name="factor">Yayılma katsayısı (0 = yayılma yok, 0.5 = klasik).</param>
    public static double[] Offsets(System.Collections.Generic.IReadOnlyList<double> scales, double pitch, double factor)
    {
        int n = scales.Count;
        var offs = new double[n];
        if (n == 0 || factor == 0) return offs;

        // Toplam fazladan genişlik (tüm simgelerin 1'den fazla büyüme miktarı)
        double G = 0;
        for (int j = 0; j < n; j++) G += scales[j] - 1;

        // Kümülatif sol toplam (i'nin solundaki simgelerin toplam büyümesi)
        double cumLeft = 0;
        for (int i = 0; i < n; i++)
        {
            // Offset: sol birikimli + yarı kendi büyümesi - toplam büyümenin yarısı
            offs[i] = factor * pitch * (cumLeft + (scales[i] - 1) / 2.0 - G / 2.0);
            cumLeft += scales[i] - 1;
        }

        return offs;
    }

    /// <summary>Ofset dizisindeki en büyük mutlak değer (pad hesabı için).</summary>
    public static double MaxAbs(double[] o)
    {
        double max = 0;
        foreach (var v in o) max = Math.Max(max, Math.Abs(v));
        return max;
    }
}
