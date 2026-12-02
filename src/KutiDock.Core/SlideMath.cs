namespace KutiDock.Core;

/// <summary>
/// 1.7.8: Otomatik gizleme kayması sırasında pencere bölgesinin de içerikle birlikte kayması için saf konum/kesim hesabı.
/// </summary>
public static class SlideMath
{
    /// <summary>
    /// Verilen kenar, yay ilerlemesi (<paramref name="progress"/>: 0 gizli → 1 yerinde) ve mesafe için
    /// gövdenin/bölgenin DIP cinsinden (dx, dy) kayma miktarı.
    /// </summary>
    public static (double dx, double dy) PlateOffsetDip(DockEdge edge, double progress, double distanceDip)
    {
        double sign = edge is DockEdge.Alt or DockEdge.Sag ? 1.0 : -1.0;
        double off = distanceDip * sign * (1.0 - progress);
        if (off == 0) off = 0;
        return edge is DockEdge.Sol or DockEdge.Sag ? (off, 0.0) : (0.0, off);
    }

    /// <summary>
    /// (0,0)-(width,height) plakası (dx, dy) kadar kaydırılıp pencere sınırına kırpıldığında görünür kalan alan oranı (0..1).
    /// </summary>
    public static double VisibleFraction(double width, double height, double dx, double dy)
    {
        if (width <= 0 || height <= 0) return 0;
        double vw = Math.Max(0, width - Math.Abs(dx));
        double vh = Math.Max(0, height - Math.Abs(dy));
        return (vw * vh) / (width * height);
    }

    /// <summary>1.7.8: Kayma anında DWM akriliği ve WPF plaka dolgusu için saf durum sonucu.</summary>
    public readonly record struct SlideAppearance(bool BlurActive, bool UseSlideFill);

    /// <summary>
    /// 1.7.8: AllowsTransparency pencerelerde DWM akriliği kayarken ya da gizliyken sabit pencere bölgesinde hayalet
    /// bırakabildiği için akrilik yalnızca kararlı görünür durumda açılır; kayarken WPF plaka dolgusu sürdürülür.
    /// </summary>
    public static SlideAppearance Backdrop(bool themeUsesBlur, bool shown, bool sliding, bool hiding) =>
        !themeUsesBlur ? new(false, false)
        : (!shown || sliding || hiding) ? new(false, true)
        : new(true, false);
}
