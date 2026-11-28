namespace KutiDock.Core;

/// <summary>Z sırasında bir üst düzey pencere (tarama için yalın veri): sınıf, dikdörtgen ve kural girdileri.</summary>
/// <param name="Ignorable">Karar dışı: kendi pencerelerimiz, görünmez/gizlenmiş/küçültülmüş, tıklamayı geçiren kaplamalar (Steam/NVIDIA katmanı).</param>
public readonly record struct ScanWindow(string ClassName, Box Rect, bool Maximized, bool HasCaption, bool Ignorable);

/// <summary>
/// 1.7.0: bir monitörde tam ekran uygulama (oyun, video) var mı, ÖN PLANDA OLMASA DA. Eski kural yalnızca ön plan
/// penceresine bakıyordu: oyun ana ekranda tam ekran açıkken ikinci ekranda Chrome'a geçilince oyunun monitöründeki
/// menü çubuğu oyunun üstünde belirip üst kenarını kapatıyordu. Burada pencereler Z sırasında (üstten alta) taranır:
/// monitörü kaplayan ilk anlamlı pencere tam ekrandır; büyük normal bir pencere (başlıklı, büyütülmüş ya da yarıdan
/// büyük) onun üstündeyse tam ekran değildir; küçük pencereler (bildirim, Discord, araç çubuğu) kararı değiştirmez.
/// </summary>
public static class FullscreenScan
{
    static readonly HashSet<string> Desktop = new(StringComparer.OrdinalIgnoreCase)
    { "Progman", "WorkerW", "Shell_TrayWnd", "Shell_SecondaryTrayWnd", "Windows.UI.Core.CoreWindow", "XamlExplorerHostIslandWindow" };

    /// <summary>Çubuk/dock'un monitöründe tam ekran bir pencere en üstteki anlamlı pencere mi.</summary>
    /// <param name="zOrderTopFirst">Üst düzey pencereler, en üsttekinden başlayarak.</param>
    public static bool Covered(IEnumerable<ScanWindow> zOrderTopFirst, Box monitor)
    {
        long monArea = Area(monitor);
        if (monArea <= 0) return false;
        foreach (var w in zOrderTopFirst)
        {
            if (w.Ignorable) continue;
            if (Desktop.Contains(w.ClassName)) { if (w.ClassName is "Progman" or "WorkerW") return false; continue; }
            long inter = Area(Intersect(w.Rect, monitor));
            if (inter <= 0) continue;
            bool covers = w.Rect.Left <= monitor.Left && w.Rect.Top <= monitor.Top && w.Rect.Right >= monitor.Right && w.Rect.Bottom >= monitor.Bottom;
            // Ön plan kuralıyla aynı (FullscreenRule.HidesDock): başlıklı büyütülmüş pencere tam ekran değil; başlıksız ve
            // monitörün ~tamamını kaplayan (kenarlıksız oyun penceresi, 1-2 piksel eksik olabilir) tam ekran.
            bool fullscreen = covers ? !(w.Maximized && w.HasCaption) : (!w.HasCaption && inter * 100 >= monArea * 98);
            if (fullscreen) return true;
            if (inter * 2 >= monArea) return false; // büyük normal pencere üstte: oyun arkada kalmış
            // küçük pencere: kararı değiştirmez
        }
        return false;
    }

    public static Box Intersect(Box a, Box b)
    {
        int l = Math.Max(a.Left, b.Left), t = Math.Max(a.Top, b.Top), r = Math.Min(a.Right, b.Right), btm = Math.Min(a.Bottom, b.Bottom);
        return r <= l || btm <= t ? new Box(0, 0, 0, 0) : new Box(l, t, r, btm);
    }

    public static long Area(Box b) => b.Right <= b.Left || b.Bottom <= b.Top ? 0 : (long)(b.Right - b.Left) * (b.Bottom - b.Top);
}

/// <summary>
/// 1.7.0: menü çubuğunun/dock'un tam ekran kararı: ön plan kuralı, Explorer bildirimi ve Z sırası taraması birleşir.
/// Alt+Enter ile oyun pencereli ↔ tam ekran geçerken her üç sinyal de bir süre değişir; karar her yoklamada yeniden
/// verildiği için durum takılı kalmaz.
/// </summary>
public static class FullscreenDecision
{
    /// <param name="foregroundCovers">Ön plan penceresi bu monitörü kaplıyor (başlıksız/özel tam ekran).</param>
    /// <param name="scanCovered">Z sırasında en üstteki anlamlı pencere bu monitörde tam ekran.</param>
    /// <param name="explorerFullscreen">Explorer'ın son ABN_FULLSCREENAPP değeri; yalnızca tek monitörde güvenilir.</param>
    /// <param name="foregroundIsDesktop">Ön plan masaüstü: Explorer bazen onu tam ekran sayar.</param>
    public static bool Hides(bool foregroundCovers, bool scanCovered, bool explorerFullscreen, bool singleMonitor, bool foregroundIsDesktop)
    {
        if (scanCovered) return true;            // oyun/video bu monitörde görünür; ön plan başka yerde olsa da
        if (foregroundIsDesktop) return false;
        if (foregroundCovers) return true;
        return explorerFullscreen && singleMonitor;
    }

    /// <summary>Yoklama aralığı (ms): tam ekran varken seyrek (oyuna yük bindirme), değilken biraz sık (Alt+Enter'i çabuk yakala).</summary>
    public static int PollIntervalMs(bool hidden) => hidden ? 1500 : 1000;
}
