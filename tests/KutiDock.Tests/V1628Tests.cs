using KutiDock.Core;
using Xunit;

namespace KutiDock.Tests;

/// <summary>1.6.28: dizin yolu (ItemUrl), masaüstü kısayolu = uygulama, Türkçe/çok sözcüklü eşleşme.</summary>
public class V1628Tests
{
    [Theory]
    [InlineData("file:C:/Users/Kutay/Desktop/DeepSeek Ajan.lnk", @"C:\Users\Kutay\Desktop\DeepSeek Ajan.lnk")]
    [InlineData("file:///C:/Users/Kutay/Belgeler/a.txt", @"C:\Users\Kutay\Belgeler\a.txt")]
    [InlineData("file:C:/Users/Kutay/Desktop/Ders%20Notu.txt", @"C:\Users\Kutay\Desktop\Ders Notu.txt")]
    [InlineData("file://NAS/paylasim/a.docx", @"\\NAS\paylasim\a.docx")]
    [InlineData(@"D:\x\y.exe", @"D:\x\y.exe")]
    public void IndexUrlBecomesRealPath(string url, string expected) => Assert.Equal(expected, StartSearch.ToFilePath(url));

    [Theory]
    [InlineData(@"C:\Users\Kutay\Desktop\DeepSeek Ajan.lnk", true)]
    [InlineData(@"C:\x\a.EXE", true)]
    [InlineData(@"C:\x\a.txt", false)]
    [InlineData(@"C:\x\Klasor", false)]
    [InlineData(null, false)]
    public void ShortcutsAndExesAreApps(string? path, bool app) => Assert.Equal(app, StartSearch.IsAppFile(path));

    [Fact] public void AppNameDropsExtension()
    {
        Assert.Equal("DeepSeek Ajan", StartSearch.AppDisplayName("DeepSeek Ajan.lnk"));
        Assert.Equal("rapor.docx", StartSearch.AppDisplayName("rapor.docx"));
    }

    [Theory]
    [InlineData("DeepSeek Ajan", "deepseek ajan")]
    [InlineData("DeepSeek Ajan", "DEEPSEEK")]
    [InlineData("DeepSeek Ajan", "ajan deepseek")]   // sıra farklı
    [InlineData("Görev Yöneticisi", "gorev")]        // Türkçe karaktersiz
    [InlineData("Görev Yöneticisi", "yönet")]
    [InlineData("Işık Ayarları", "isik")]            // ı/I ↔ i
    [InlineData("İndirilenler", "indir")]
    public void TurkishAndMultiWordQueriesMatch(string name, string query) => Assert.True(WinSearch.Score(name, query) > 0, $"{name} / {query}");

    [Fact] public void ExactStillBeatsFolded() =>
        Assert.True(WinSearch.Score("Görev", "görev") > WinSearch.Score("Görev", "gorev"));

    [Fact] public void UnrelatedDoesNotMatch() => Assert.Equal(0, WinSearch.Score("Hesap Makinesi", "deepseek ajan"));
}
