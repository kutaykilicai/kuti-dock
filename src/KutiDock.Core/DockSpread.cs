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
        if (n == 0 || factor == 0) return new double[n];
        var sizes = new double[n];
        Array.Fill(sizes, pitch);
        return Offsets(scales, sizes, factor);
    }

    /// <summary>
    /// Her yuvanın kendi yerleşim boyutuna (sabitlenmiş kart 54, çalışan simge 42 vb.) göre eksen boyunca yayılma kayması.
    /// <para>
    /// G = Σ(s_j - 1)·size_j; off_i = factor · (Σ_{j &lt; i}(s_j - 1)·size_j + (s_i - 1)·size_i/2 - G/2).
    /// </para>
    /// </summary>
    /// <param name="scales">Her yuvanın anlık ölçeği (1 = normal boyut).</param>
    /// <param name="sizes">Her yuvanın yerleşim boyutu (yatayda genişlik, dikeyde yükseklik; kenar boşluğu dahil).</param>
    /// <param name="factor">Yayılma katsayısı (0 = yayılma yok, 0.5 = klasik).</param>
    public static double[] Offsets(System.Collections.Generic.IReadOnlyList<double> scales, System.Collections.Generic.IReadOnlyList<double> sizes, double factor)
    {
        int n = scales.Count;
        if (sizes.Count != n) throw new ArgumentException("Ölçek ve boyut listelerinin uzunluğu eşit olmalı.", nameof(sizes));
        var offs = new double[n];
        if (n == 0 || factor == 0) return offs;

        // Toplam büyüme genişliği (her yuvanın kendi yerleşim boyutuna göre)
        double G = 0;
        for (int j = 0; j < n; j++) G += (scales[j] - 1) * sizes[j];

        // Kümülatif sol toplam (i'nin solundaki yuvaların toplam büyümesi)
        double cumLeft = 0;
        for (int i = 0; i < n; i++)
        {
            double extra = (scales[i] - 1) * sizes[i];
            offs[i] = factor * (cumLeft + extra / 2.0 - G / 2.0);
            cumLeft += extra;
        }

        return offs;
    }

    /// <summary>
    /// Uç yuvaların yayılma sırasında dışarı doğru alabileceği en fazla yer (DIP, yukarı yuvarlanmış).
    /// Plakayı her karede yeniden boyutlandırmadan baştan ayrılacak kenar boşluğu için kullanılır.
    /// </summary>
    public static double Reserve(double icon, double max, double pitch, double factor)
    {
        if (icon <= 0 || max <= icon || pitch <= 0 || factor <= 0) return 0;
        double best = 0;
        for (int step = 0; step < 16; step++)
        {
            double x = step * (pitch / 16.0);
            double G = 0;
            for (int k = -12; k <= 12; k++)
                G += (Magnify.Scale(x - k * pitch, icon, max, 1) - 1) * pitch;
            double reserve = factor * G / 2.0;
            if (reserve > best) best = reserve;
        }
        return Math.Ceiling(best);
    }

    /// <summary>Ofset dizisindeki en büyük mutlak değer (pad hesabı için).</summary>
    public static double MaxAbs(double[] o)
    {
        double max = 0;
        foreach (var v in o) max = Math.Max(max, Math.Abs(v));
        return max;
    }
}
