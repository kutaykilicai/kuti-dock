// Kuti Dock 1.7.9 (özgün kod, MIT © 2026 Kutay Kılıç): üst menü çubuğunun Uygulamalar, Pencereler ve uygulama pencere menüsü sağlayıcıları.
using System.Diagnostics;
using System.Text.Json;
using System.Windows.Media;
using KutiDock.Core;
using KutiDock.Mac.Interop;
using static KutiDock.Mac.Interop.NativeMethods;

namespace KutiDock.Mac.Core;

internal static class MenuBarProviders
{
    const int MaxIconCache = 160;
    static readonly Dictionary<string, ImageSource?> IconCache = new(StringComparer.OrdinalIgnoreCase);

    static string PinnedTaskbarDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");

    /// <summary>
    /// Sabitlenmiş ve sık kullanılan uygulamaları listeler: Windows görev çubuğu sabitlemeleri + varsa mac-dock.json +
    /// boşsa DefaultApps adayları. Çalışan pencerelerle eşleşenler işaretlenir.
    /// </summary>
    public static List<MenuAppEntry> GetApps(IReadOnlyList<OpenWindow>? openWindows = null)
    {
        var pinned = new List<MenuAppEntry>();
        try
        {
            if (Directory.Exists(PinnedTaskbarDir))
            {
                foreach (var lnk in Directory.GetFiles(PinnedTaskbarDir, "*.lnk")
                    .Concat(Directory.GetFiles(PinnedTaskbarDir, "*.url"))
                    .OrderBy(File.GetCreationTimeUtc))
                {
                    pinned.Add(new MenuAppEntry(Path.GetFileNameWithoutExtension(lnk), lnk, Pinned: true));
                }
            }
        }
        catch (Exception) { }

        // Mac dock yapılandırmasında ek sabitlenmiş uygulamalar varsa ekle (Start hariç)
        try
        {
            if (File.Exists(DockConfig.FilePath))
            {
                var doc = JsonSerializer.Deserialize<DockConfig>(File.ReadAllText(DockConfig.FilePath), new JsonSerializerOptions
                {
                    Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() },
                });
                if (doc?.Items is { Count: > 0 })
                {
                    foreach (var item in doc.Items)
                    {
                        if (string.IsNullOrWhiteSpace(item.Target) || MenuBarApps.IsStartTarget(item.Target)) continue;
                        pinned.Add(new MenuAppEntry(item.Name, item.Target, item.Arguments, Pinned: true));
                    }
                }
            }
        }
        catch (Exception) { }

        var defaults = new List<MenuAppEntry>();
        if (pinned.Count == 0)
        {
            foreach (var d in DefaultApps.Discover())
            {
                if (!MenuBarApps.IsStartTarget(d.Target))
                    defaults.Add(new MenuAppEntry(d.Name, d.Target, d.Arguments, Pinned: false));
            }
        }

        var runningKeys = new List<string>();
        if (openWindows is not null)
        {
            foreach (var w in openWindows)
            {
                if (!string.IsNullOrWhiteSpace(w.AppKey)) runningKeys.Add(w.AppKey);
                if (!string.IsNullOrWhiteSpace(w.AppName)) runningKeys.Add(w.AppName);
            }
        }

        var list = MenuBarApps.BuildList(pinned, defaults, runningKeys);
        // Çalışan pencere anahtarlarıyla isim/hedef üzerinden basit eşleşme
        if (openWindows is { Count: > 0 })
        {
            var runningNames = new HashSet<string>(openWindows.Select(w => w.AppName), StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < list.Count; i++)
            {
                var e = list[i];
                if (!e.Running && runningNames.Contains(e.Name))
                    list[i] = e with { Running = true };
            }
        }
        return list;
    }

    /// <summary>Verilen hedef yol veya AUMID için önbellekli 256 px kabuk simgesi.</summary>
    public static ImageSource? IconFor(string? target)
    {
        if (string.IsNullOrWhiteSpace(target)) return null;
        if (IconCache.TryGetValue(target, out var cached)) return cached;
        if (IconCache.Count >= MaxIconCache) IconCache.Clear();
        var icon = ShellItems.Icon(target);
        IconCache[target] = icon;
        return icon;
    }

    /// <summary>Açık bir pencerenin simgesini AppKey veya süreç yolundan çözer.</summary>
    public static ImageSource? IconForWindow(OpenWindow w)
    {
        if (string.IsNullOrWhiteSpace(w.AppKey)) return null;
        string? target = null;
        if (w.AppKey.StartsWith("aumid:", StringComparison.OrdinalIgnoreCase))
        {
            target = ShellItems.AppsFolder + w.AppKey[6..];
        }
        else if (File.Exists(w.AppKey))
        {
            target = w.AppKey;
        }
        else if (w.Handle != 0)
        {
            var identity = AppIdentity.FromWindow(new IntPtr(w.Handle), "");
            target = identity.Aumid is not null ? ShellItems.AppsFolder + identity.Aumid : identity.ExePath;
        }
        return IconFor(target);
    }

    /// <summary>Öndeki uygulama pencere menüsünden seçilen komutu uygular.</summary>
    public static void ExecuteWindowAction(
        IntPtr target,
        string appName,
        bool isDesktop,
        MenuBarWindowActionItem item,
        Action<AboutInfo> showAbout)
    {
        switch (item.Kind)
        {
            case MenuBarWindowActionKind.Minimize:
                if (IsWindow(target)) WindowActions.Minimize(target);
                break;
            case MenuBarWindowActionKind.ToggleMaximize:
                WindowActions.ToggleMaximize(target);
                break;
            case MenuBarWindowActionKind.SnapLeft:
            case MenuBarWindowActionKind.SnapRight:
                _ = DeliverShortcutAsync(target, item.Arg, isDesktop);
                break;
            case MenuBarWindowActionKind.CloseWindow:
                if (IsWindow(target)) WindowActions.Close(target);
                break;
            case MenuBarWindowActionKind.About:
                showAbout(MenuCommands.About(target, appName));
                break;
            case MenuBarWindowActionKind.RevealLocation:
            {
                var info = MenuCommands.About(target, appName);
                static bool Exists(string p) => File.Exists(p) || Directory.Exists(p);
                if (!info.CanReveal(Exists) || !MenuCommands.Reveal(info.ExePath))
                    showAbout(info);
                break;
            }
            case MenuBarWindowActionKind.HideAllAppWindows:
                foreach (var w in WindowActions.AppWindows(target, same: true)) WindowActions.Minimize(w);
                break;
            case MenuBarWindowActionKind.HideOthers:
                foreach (var w in WindowActions.AppWindows(target, same: false)) WindowActions.Minimize(w);
                break;
            case MenuBarWindowActionKind.QuitApp:
                foreach (var w in WindowActions.AppWindows(target, same: true)) WindowActions.Close(w);
                break;
            case MenuBarWindowActionKind.OpenExplorer:
                ShellStart("explorer.exe");
                break;
            case MenuBarWindowActionKind.OpenFolder:
                if (!string.IsNullOrWhiteSpace(item.Arg)) ShellStart("explorer.exe", item.Arg);
                break;
            case MenuBarWindowActionKind.OpenTaskManager:
                ShellStart("taskmgr.exe");
                break;
        }
    }

    static async Task DeliverShortcutAsync(IntPtr target, string? shortcut, bool desktop)
    {
        try { await MenuCommands.SendShortcutAsync(target, shortcut, desktop); }
        catch (Exception ex) { Log.Error(ex, $"Window shortcut {shortcut}"); }
    }

    static void ShellStart(string file, string? args = null)
    {
        try { Process.Start(new ProcessStartInfo(file, args ?? "") { UseShellExecute = true })?.Dispose(); }
        catch (Exception ex) { Log.Error(ex, $"Starting {file}"); }
    }
}
