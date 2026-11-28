namespace KutiDock.Core;

/// <summary>
/// 1.7.0: dock aramasının Başlat (Win tuşu) aramasıyla aynı sonuçları vermesi için kurallar.
/// Kaynaklar (Başlat'ın kendisinin kullandığı kaynaklar):
///  • Uygulamalar: Başlat'taki uygulama listesi (shell:AppsFolder; Get-StartApps ile aynı liste).
///  • Dosya/belge/klasör: Windows Search dizini (SystemIndex), sorgusu ISearchQueryHelper.GenerateSQLFromUserQuery ile,
///    yani Gezgin ve Başlat'ın kendi kullanıcı sorgusu SQL'i: ad/özellik tam eşleşme 999, kelime başı 980, içerik 890/880;
///    sıralama System.Search.Rank. Eskiden ad içinde LIKE '%…%' ve son değişiklik sırası vardı, dört klasörle sınırlıydı.
///  • Ayarlar: <see cref="SettingsCatalog"/> (Windows'un iç ayar kataloğu herkese açık değil).
/// Everything isteğe bağlı İKİNCİL kaynaktır: dizinde olmayan dosyalar dizin sonuçlarının ardına eklenir.
/// </summary>
public static class StartSearch
{
    static readonly string[] NoiseSegments = { "\\$recycle.bin\\", "\\windowsapps\\", "\\system volume information\\", "\\appdata\\local\\temp\\" };

    /// <summary>Dizinde olsa da Başlat'ın dosya sonucu olarak göstermediği öğeler: Başlat menüsü kısayolları (zaten Uygulamalar'da), çöp, geçici.</summary>
    public static bool ShowAsFile(string? path, IEnumerable<string> startMenuRoots)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        var p = path.Replace('/', '\\');
        var low = p.ToLowerInvariant();
        if (NoiseSegments.Any(low.Contains)) return false;
        if (low.EndsWith("\\desktop.ini")) return false;
        foreach (var root in startMenuRoots)
        {
            if (string.IsNullOrWhiteSpace(root)) continue;
            var r = root.Replace('/', '\\').TrimEnd('\\') + "\\";
            if (p.StartsWith(r, StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    /// <summary>Birincil sonuçların ardına ikincil kaynağın (Everything) yeni olanları; aynı yol ikinci kez gelmez.</summary>
    public static List<QuickHit> AppendSecondary(IReadOnlyList<QuickHit> primary, IEnumerable<QuickHit> secondary, int take)
    {
        var seen = new HashSet<string>(primary.Select(h => Norm(h.Target)), StringComparer.OrdinalIgnoreCase);
        var list = primary.Take(take).ToList();
        foreach (var h in secondary)
        {
            if (list.Count >= take) break;
            if (seen.Add(Norm(h.Target))) list.Add(h);
        }
        return list;
    }

    static string Norm(string? p) => (p ?? "").Replace('/', '\\').TrimEnd('\\');

    /// <summary>Dizin yolu ("file:C:/Users/…" ya da "C:\Users\…") düz Windows yoluna.</summary>
    public static string ToFilePath(string? urlOrPath)
    {
        if (string.IsNullOrEmpty(urlOrPath)) return "";
        var s = urlOrPath;
        if (s.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
        {
            s = s[5..];
            bool unc = s.StartsWith("//") && !s.StartsWith("///") && !(s.Length > 3 && s[3] == ':'); // file://sunucu/paylaşım → \\sunucu\paylaşım
            s = unc ? "\\\\" + s[2..] : s.TrimStart('/');
        }
        s = s.Replace('/', '\\');
        // Dizin adresi bazen yüzde kodlu gelir (boşluk %20, Türkçe harfler); çözülen yol yoksa ve kodlu görünüyorsa çözülmüş hâli kullan
        if (s.Contains('%'))
        {
            try { var d = Uri.UnescapeDataString(s); if (d != s) return d; } catch (Exception) { }
        }
        return s;
    }

    static readonly string[] AppExtensions = { ".lnk", ".exe", ".appref-ms" };

    /// <summary>Dizinden gelen bu dosya Başlat'ta "Uygulama" olarak çıkar mı (masaüstü/başka klasördeki kısayol ve exe).</summary>
    public static bool IsAppFile(string? path) =>
        !string.IsNullOrEmpty(path) && AppExtensions.Contains(System.IO.Path.GetExtension(path).ToLowerInvariant());

    /// <summary>Uygulama dosyasının görünen adı: uzantısız ("DeepSeek Ajan.lnk" → "DeepSeek Ajan").</summary>
    public static string AppDisplayName(string? nameOrPath)
    {
        var n = System.IO.Path.GetFileName(nameOrPath ?? "");
        return IsAppFile(n) ? System.IO.Path.GetFileNameWithoutExtension(n) : n;
    }

    /// <summary>Uygulama listesindeki yinelenen adları atar (Başlat bir adı bir kez gösterir); ilk gelen kalır.</summary>
    public static List<(string Name, string Target)> DistinctApps(IEnumerable<(string Name, string Target)> apps)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        return apps.Where(a => !string.IsNullOrWhiteSpace(a.Name) && seen.Add(a.Name.Trim())).ToList();
    }
}
