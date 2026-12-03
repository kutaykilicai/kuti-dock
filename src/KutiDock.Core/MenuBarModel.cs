using System.Globalization;

namespace KutiDock.Core;

/// <summary>1.7.9: Üst menü çubuğunun sol tarafındaki yararlı hap kontrolleri.</summary>
public enum MenuBarSegmentKind
{
    Start,
    FrontApp,
    Apps,
    Windows,
    SystemStats,
}

/// <summary>Sol kontrol şeridindeki tek bir hap öğesinin saf tanımı.</summary>
public sealed record MenuBarSegmentSpec(
    MenuBarSegmentKind Kind,
    string Label,
    string AutomationName,
    bool IsPillGrouped = false);

/// <summary>Sol taraf kontrol modeli: sırayı, uygulama adı kırpmayı ve erişilebilir adları üretir.</summary>
public static class MenuBarLayoutModel
{
    public const int DefaultAppNameMaxChars = 28;

    /// <summary>Sol taraftaki 5 kontrolü sabit sırada üretir (işlevsiz Dosya/Düzen/Görüntü/Pencere/Yardım yoktur).</summary>
    public static IReadOnlyList<MenuBarSegmentSpec> LeftSegments(
        string? frontAppName,
        int openWindowCount,
        int? cpuPercent,
        int? ramPercent)
    {
        string app = TruncateAppName(frontAppName);
        int count = Math.Max(0, openWindowCount);
        string winLabel = count > 0 ? $"Pencereler ({count})" : "Pencereler";
        string stats = MenuBarStatsText.FormatPill(cpuPercent, ramPercent);
        return
        [
            new MenuBarSegmentSpec(MenuBarSegmentKind.Start, "Başlat", "Başlat menüsü"),
            new MenuBarSegmentSpec(MenuBarSegmentKind.FrontApp, app, $"Öndeki uygulama: {app}"),
            new MenuBarSegmentSpec(MenuBarSegmentKind.Apps, "Uygulamalar", "Sabitlenmiş ve sık uygulamalar", IsPillGrouped: true),
            new MenuBarSegmentSpec(MenuBarSegmentKind.Windows, winLabel, $"Açık pencereler ({count})", IsPillGrouped: true),
            new MenuBarSegmentSpec(MenuBarSegmentKind.SystemStats, stats, $"Sistem durumu: {stats}"),
        ];
    }

    /// <summary>Uzun uygulama adlarını çubuğu taşırmayacak biçimde kısaltır; boşsa "Masaüstü" döner.</summary>
    public static string TruncateAppName(string? name, int maxChars = DefaultAppNameMaxChars)
    {
        var t = (name ?? "").Trim();
        if (t.Length == 0) return "Masaüstü";
        if (maxChars >= 4 && t.Length > maxChars) return t[..(maxChars - 1)].TrimEnd() + "…";
        return t;
    }
}

/// <summary>"Uygulamalar" açılır listesindeki tek bir uygulama girdisi.</summary>
public sealed record MenuAppEntry(
    string Name,
    string Target,
    string? Arguments = null,
    bool Pinned = true,
    bool Running = false);

/// <summary>"Uygulamalar" açılır listesi için birleştirme, eleme ve tekilleştirme mantığı.</summary>
public static class MenuBarApps
{
    public const int DefaultMaxItems = 18;

    /// <summary>Sentetik Başlat öğesi "Uygulamalar" listesinde yinelenmez.</summary>
    public static bool IsStartTarget(string? target)
    {
        if (string.IsNullOrWhiteSpace(target)) return false;
        var t = target.Trim();
        return t.Equals("gravitone:start", StringComparison.OrdinalIgnoreCase)
            || t.Equals("windock:start", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Sabitlenmiş öğeleri (boşsa varsayılan adayları) tekilleştirip sıralar, çalışan durumunu işaretler.
    /// </summary>
    public static List<MenuAppEntry> BuildList(
        IEnumerable<MenuAppEntry> pinned,
        IEnumerable<MenuAppEntry>? fallbackDefaults = null,
        IEnumerable<string>? runningTargets = null,
        int maxItems = DefaultMaxItems)
    {
        int cap = Math.Max(1, maxItems);
        var runningSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (runningTargets is not null)
        {
            foreach (var r in runningTargets)
            {
                if (!string.IsNullOrWhiteSpace(r))
                    runningSet.Add(NormalizeKey(r));
            }
        }

        var result = new List<MenuAppEntry>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void TryAdd(MenuAppEntry entry)
        {
            if (result.Count >= cap) return;
            if (string.IsNullOrWhiteSpace(entry.Target) || IsStartTarget(entry.Target)) return;
            string target = entry.Target.Trim();
            string name = string.IsNullOrWhiteSpace(entry.Name)
                ? DeriveName(target)
                : entry.Name.Trim();
            if (name.Length == 0) name = target;

            string key = NormalizeKey(target);
            if (!seen.Add(key)) return;
            bool isRunning = entry.Running || runningSet.Contains(key);
            result.Add(entry with { Name = name, Target = target, Running = isRunning });
        }

        foreach (var item in pinned)
            TryAdd(item);

        if (result.Count == 0 && fallbackDefaults is not null)
        {
            foreach (var item in fallbackDefaults)
                TryAdd(item);
        }

        return result;
    }

    static string DeriveName(string target)
    {
        int slash = Math.Max(target.LastIndexOf('\\'), target.LastIndexOf('/'));
        string file = slash >= 0 ? target[(slash + 1)..] : target;
        int dot = file.LastIndexOf('.');
        return dot > 0 && !file.Contains('!') && file.Length - dot <= 5 ? file[..dot] : file;
    }

    static string NormalizeKey(string target) => target.Trim().Replace('/', '\\');
}

/// <summary>"Pencereler" açılır listesi için filtreleme ve sıralama kuralları.</summary>
public static class MenuBarWindows
{
    /// <summary>Geçersiz veya tamamen boş pencereleri eler; öndeki pencere önce, küçültülenler sonda olacak biçimde kümeler.</summary>
    public static List<WindowGroup> PrepareGroups(IEnumerable<OpenWindow> windows)
    {
        var valid = windows
            .Where(w => w.Handle != 0 && (!string.IsNullOrWhiteSpace(w.AppName) || !string.IsNullOrWhiteSpace(w.Title)))
            .ToList();

        return valid
            .GroupBy(w => string.IsNullOrWhiteSpace(w.AppKey) ? w.AppName : w.AppKey, StringComparer.OrdinalIgnoreCase)
            .Select(g =>
            {
                var ordered = g
                    .OrderByDescending(w => w.Foreground)
                    .ThenBy(w => w.Minimized)
                    .ToList();
                string appName = string.IsNullOrWhiteSpace(ordered[0].AppName) ? "Uygulama" : ordered[0].AppName.Trim();
                return new WindowGroup(g.Key, appName, ordered);
            })
            .OrderByDescending(g => g.Windows.Any(w => w.Foreground))
            .ThenBy(g => g.Windows.All(w => w.Minimized))
            .ThenBy(g => g.AppName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    /// <summary>Düz liste olarak öndeki → normal → küçültülmüş sırasıyla döndürür.</summary>
    public static List<OpenWindow> PrepareFlat(IEnumerable<OpenWindow> windows) =>
        windows
            .Where(w => w.Handle != 0 && (!string.IsNullOrWhiteSpace(w.AppName) || !string.IsNullOrWhiteSpace(w.Title)))
            .OrderByDescending(w => w.Foreground)
            .ThenBy(w => w.Minimized)
            .ToList();
}

/// <summary>Öndeki uygulama adına tıklanınca açılan pencere menüsünün komut türleri.</summary>
public enum MenuBarWindowActionKind
{
    Separator,
    Minimize,
    ToggleMaximize,
    SnapLeft,
    SnapRight,
    CloseWindow,
    About,
    RevealLocation,
    HideAllAppWindows,
    HideOthers,
    QuitApp,
    OpenExplorer,
    OpenFolder,
    OpenTaskManager,
}

/// <summary>Öndeki uygulamanın pencere menüsündeki tek bir öğe.</summary>
public sealed record MenuBarWindowActionItem(
    string Text,
    MenuBarWindowActionKind Kind,
    string? Arg = null,
    string? Shortcut = null,
    bool IsDestructive = false)
{
    public bool IsSeparator => Kind == MenuBarWindowActionKind.Separator;
    public static readonly MenuBarWindowActionItem SeparatorItem = new("-", MenuBarWindowActionKind.Separator);
}

/// <summary>Öndeki uygulamanın pencere menüsünü (küçült / büyüt / kapat / hakkında) üretir.</summary>
public static class MenuBarWindowMenu
{
    public static List<MenuBarWindowActionItem> For(string? appName, bool isDesktop, bool isZoomed, bool hasWindow)
    {
        string name = MenuBarLayoutModel.TruncateAppName(appName, 24);
        if (isDesktop || !hasWindow)
        {
            return
            [
                new("Yeni Gezgin penceresi", MenuBarWindowActionKind.OpenExplorer),
                MenuBarWindowActionItem.SeparatorItem,
                new("Masaüstü", MenuBarWindowActionKind.OpenFolder, "shell:Desktop"),
                new("İndirilenler", MenuBarWindowActionKind.OpenFolder, "shell:Downloads"),
                new("Bu Bilgisayar", MenuBarWindowActionKind.OpenFolder, "shell:MyComputerFolder"),
                new("Geri Dönüşüm Kutusu", MenuBarWindowActionKind.OpenFolder, "shell:RecycleBinFolder"),
                MenuBarWindowActionItem.SeparatorItem,
                new("Görev Yöneticisi", MenuBarWindowActionKind.OpenTaskManager, Shortcut: "Ctrl+Shift+Esc"),
            ];
        }

        return
        [
            new("Küçült", MenuBarWindowActionKind.Minimize),
            new(isZoomed ? "Önceki boyuta döndür" : "Büyüt", MenuBarWindowActionKind.ToggleMaximize),
            new("Sola yasla", MenuBarWindowActionKind.SnapLeft, "Win+Left", "Win+Sol"),
            new("Sağa yasla", MenuBarWindowActionKind.SnapRight, "Win+Right", "Win+Sağ"),
            MenuBarWindowActionItem.SeparatorItem,
            new("Pencereyi kapat", MenuBarWindowActionKind.CloseWindow, Shortcut: "Alt+F4", IsDestructive: true),
            MenuBarWindowActionItem.SeparatorItem,
            new($"{name} hakkında…", MenuBarWindowActionKind.About),
            new("Dosya konumunu göster", MenuBarWindowActionKind.RevealLocation),
            new("Tüm pencerelerini küçült", MenuBarWindowActionKind.HideAllAppWindows),
            new("Diğerlerini gizle", MenuBarWindowActionKind.HideOthers),
            MenuBarWindowActionItem.SeparatorItem,
            new($"{name} uygulamasından çık", MenuBarWindowActionKind.QuitApp, IsDestructive: true),
        ];
    }
}

/// <summary>
/// 1.7.9: Sistem durumu (CPU / RAM) örnekleme politikası.
/// Çubuk gizliyken veya duraklatılmışken durur; görünürken 2 sn'den sık örnekleme yapmaz.
/// </summary>
public static class SystemMetricsPolicy
{
    public const int MinSampleIntervalMs = 2000;

    /// <summary>Verilen anda yeni bir CPU/RAM ölçümü alınıp alınmayacağını belirler.</summary>
    public static bool ShouldSample(bool anyBarVisible, bool paused, long nowMs, long lastSampleMs)
    {
        if (!anyBarVisible || paused) return false;
        if (lastSampleMs == long.MinValue) return true;
        if (nowMs < lastSampleMs) return false;
        return nowMs - lastSampleMs >= MinSampleIntervalMs;
    }
}

/// <summary>Menü çubuğundaki küçük sistem durumu hapı için metin ve ipucu biçimlendirici.</summary>
public static class MenuBarStatsText
{
    public static string FormatPill(int? cpuPercent, int? ramPercent)
    {
        string cpu = cpuPercent is int c ? $"%{Math.Clamp(c, 0, 100)}" : "—";
        string ram = ramPercent is int r ? $"%{Math.Clamp(r, 0, 100)}" : "—";
        return $"CPU {cpu} · RAM {ram}";
    }

    public static string FormatTooltip(int? cpuPercent, int? ramPercent, ulong ramUsedBytes, ulong ramTotalBytes)
    {
        string cpu = cpuPercent is int c ? $"%{Math.Clamp(c, 0, 100)}" : "ölçülüyor";
        string ram = ramPercent is int r ? $"%{Math.Clamp(r, 0, 100)}" : "—";
        if (ramTotalBytes > 0)
        {
            double usedGb = ramUsedBytes / 1073741824.0;
            double totalGb = ramTotalBytes / 1073741824.0;
            return $"CPU: {cpu}\nRAM: {ram} ({usedGb.ToString("0.0", Format.Tr)} / {totalGb.ToString("0.0", Format.Tr)} GB)\nGörev Yöneticisi için tıkla";
        }
        return $"CPU: {cpu}\nRAM: {ram}\nGörev Yöneticisi için tıkla";
    }
}
