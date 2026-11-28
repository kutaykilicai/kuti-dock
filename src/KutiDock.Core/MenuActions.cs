using System.Globalization;

namespace KutiDock.Core;

/// <summary>
/// 1.7.0: üst çubuk menülerindeki kısayol komutlarının (Kes, Kopyala, Yapıştır…) nasıl teslim edileceği.
/// Eskiden her komut menü kapanıp 90 ms sonra öndeki pencereye SendInput ile basılıyordu: büyük pencerelerde (Chromium,
/// Office, Cursor gibi ağır uygulamalar) pencere öne gelip odağı yerleştirmeden tuşlar gidiyor, Kes/Kopyala sessizce
/// boşa gidiyordu. Artık önce pencerenin gerçekten öne geçmesi beklenir; klasik metin kutularına doğrudan WM_CUT/WM_COPY/
/// WM_PASTE gönderilir (odak sorunu olmaz); diğerlerine tuşlar modifiye tuş önce olacak biçimde kısa aralıkla basılır.
/// </summary>
public static class MenuActions
{
    public const uint WmCut = 0x0300, WmCopy = 0x0301, WmPaste = 0x0302, WmUndo = 0x0304;
    public const uint EmSetSel = 0x00B1;

    /// <summary>Kısayolun klasik denetim karşılığı (0: yok → tuşlarla gönderilir). Ctrl+A için <see cref="EmSetSel"/>.</summary>
    public static uint EditMessage(string? shortcut) => (shortcut ?? "").Replace(" ", "").ToUpperInvariant() switch
    {
        "CTRL+X" => WmCut,
        "CTRL+C" => WmCopy,
        "CTRL+V" => WmPaste,
        "CTRL+Z" => WmUndo,
        "CTRL+A" => EmSetSel,
        _ => 0,
    };

    /// <summary>Odaktaki alt pencerenin sınıfı WM_CUT/WM_COPY/WM_PASTE'i anlıyor mu (Edit, RichEdit, Scintilla, ComboBox içindeki Edit).</summary>
    public static bool UnderstandsEditMessages(string? className)
    {
        if (string.IsNullOrEmpty(className)) return false;
        return className.Equals("Edit", StringComparison.OrdinalIgnoreCase)
            || className.StartsWith("RichEdit", StringComparison.OrdinalIgnoreCase)
            || className.StartsWith("RICHEDIT", StringComparison.OrdinalIgnoreCase)
            || className.StartsWith("Scintilla", StringComparison.OrdinalIgnoreCase)
            || className.StartsWith("TextBox", StringComparison.OrdinalIgnoreCase) && className.Contains("Edit", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Pencerenin öne geçmesi için beklenecek en çok süre (ms) ve yoklama aralığı.</summary>
    public const int ActivateWaitMs = 600, ActivatePollMs = 20;

    /// <summary>Modifiye tuşlar basıldıktan sonra asıl tuştan önceki bekleme (ms): ağır uygulamalar sırayı kaçırmasın.</summary>
    public const int ModifierGapMs = 12;

    /// <summary>Pencere öne geçti mi (ya da geçmiş sayılır): hedef öndeyse ya da bekleme bittiyse tuş gönderilir.</summary>
    public static bool ReadyToSend(bool targetIsForeground, int waitedMs) => targetIsForeground || waitedMs >= ActivateWaitMs;
}

/// <summary>"Hakkında" penceresinin metni: uygulamanın adı, sürümü, yayıncısı ve nerede durduğu.</summary>
public sealed record AboutInfo(string Name, string? Version, string? Publisher, string? Description, string? ExePath, string? Aumid, int? Pid, bool Elevated)
{
    /// <summary>Gösterilecek satırlar (etiket, değer); boş olanlar atılır.</summary>
    public IReadOnlyList<(string Label, string Value)> Lines()
    {
        var l = new List<(string, string)>();
        void Add(string label, string? v) { if (!string.IsNullOrWhiteSpace(v)) l.Add((label, v!.Trim())); }
        Add("Sürüm", Version);
        Add("Yayıncı", Publisher);
        Add("Açıklama", Description);
        Add("Konum", ExePath);
        Add("Uygulama kimliği", Aumid);
        if (Pid is int p && p > 0) Add("Süreç", p.ToString(CultureInfo.InvariantCulture) + (Elevated ? " (yönetici)" : ""));
        return l;
    }

    /// <summary>Dosya konumu gösterilebilir mi: yol var, ve (kontrol edilebiliyorsa) var.</summary>
    public bool CanReveal(Func<string, bool> exists) => !string.IsNullOrWhiteSpace(ExePath) && exists(ExePath!);

    /// <summary>Konum okunamadıysa nedenini açıklayan tek cümle.</summary>
    public string? WhyNoLocation(Func<string, bool> exists) => CanReveal(exists) ? null
        : Elevated ? "Bu uygulama yönetici olarak çalışıyor; konumu okunamadı."
        : string.IsNullOrWhiteSpace(ExePath) ? "Bu uygulamanın konumu Windows tarafından verilmiyor (korumalı ya da Mağaza uygulaması)."
        : "Dosya artık yerinde değil.";

    /// <summary>"Uygulama hakkında" için ad: süreç adından sondaki .exe atılır, boşsa pencere başlığı kullanılır.</summary>
    public static string DisplayName(string? appName, string? exePath, string? windowTitle)
    {
        if (!string.IsNullOrWhiteSpace(appName)) return appName!.Trim();
        if (!string.IsNullOrWhiteSpace(exePath)) return Path.GetFileNameWithoutExtension(exePath!);
        return string.IsNullOrWhiteSpace(windowTitle) ? "Uygulama" : windowTitle!.Trim();
    }
}

/// <summary>Girdi dili göstergesi (görev çubuğundaki "TUR/ENG" karşılığı): LANGID → "TR".</summary>
public static class InputLanguage
{
    public static string Short(int langId)
    {
        int primary = langId & 0xFFFF;
        try { return new CultureInfo(primary).TwoLetterISOLanguageName.ToUpperInvariant(); }
        catch (CultureNotFoundException) { return "??"; }
    }
}

/// <summary>Çubuktaki ses simgesinde fare tekerleği: bir çentik %2, sınırlı 0-1; ortaya tık sessize alır.</summary>
public static class VolumeStep
{
    public const double Notch = 0.02;

    public static double Apply(double current, int wheelDelta)
    {
        double next = current + wheelDelta / 120.0 * Notch;
        return Math.Round(Math.Clamp(next, 0, 1), 2);
    }
}

/// <summary>Açık pencerelerin görev çubuğu tarzı listesi (uygulamaya göre kümeli): Görev Görünümü düğmesine sağ tık.</summary>
public sealed record OpenWindow(long Handle, string AppKey, string AppName, string Title, bool Minimized, bool Foreground);

public sealed record WindowGroup(string AppKey, string AppName, IReadOnlyList<OpenWindow> Windows);

public static class OpenWindowList
{
    /// <summary>Uygulamaya göre kümeler; kümeler ada göre, her kümede pencereler gelen (Z) sırasıyla.</summary>
    public static List<WindowGroup> Group(IEnumerable<OpenWindow> windows) =>
        windows.GroupBy(w => w.AppKey, StringComparer.OrdinalIgnoreCase)
            .Select(g => new WindowGroup(g.Key, g.First().AppName, g.ToList()))
            .OrderBy(g => g.AppName, StringComparer.CurrentCultureIgnoreCase).ToList();

    /// <summary>Menüde görünen başlık: uzunsa kısaltılır, boşsa uygulama adı; küçültülmüşse işaretlenir.</summary>
    public static string Label(OpenWindow w, int max = 56)
    {
        var t = string.IsNullOrWhiteSpace(w.Title) ? w.AppName : w.Title.Trim();
        if (t.Length > max) t = t[..(max - 1)] + "…";
        return w.Minimized ? t + "  (küçültülmüş)" : t;
    }
}
