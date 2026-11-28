using KutiDock.Core;
using Xunit;

public class FullscreenScanTests
{
    static readonly Box Mon1 = new(0, 0, 2560, 1440);
    static readonly Box Mon2 = new(2560, 0, 4480, 1080);
    static ScanWindow Game(Box r) => new("UnrealWindow", r, false, false, false);
    static ScanWindow Chrome(Box r) => new("Chrome_WidgetWin_1", r, true, true, false);

    [Fact] public void GameCoveringMonitorOneWhileChromeIsInForegroundOnMonitorTwo()
    {
        var z = new[] { Chrome(new Box(2560, 0, 4480, 1040)), Game(Mon1) };
        Assert.True(FullscreenScan.Covered(z, Mon1));
        Assert.False(FullscreenScan.Covered(z, Mon2));
    }

    [Fact] public void MaximizedWindowWithCaptionIsNotFullscreen() =>
        Assert.False(FullscreenScan.Covered(new[] { new ScanWindow("Notepad", Mon1, true, true, false) }, Mon1));

    [Fact] public void BorderlessGameFewPixelsShortStillCounts() =>
        Assert.True(FullscreenScan.Covered(new[] { Game(new Box(0, 0, 2560, 1438)) }, Mon1));

    [Fact] public void SmallOverlayOnTopDoesNotHideTheGame()
    {
        var overlay = new ScanWindow("Overlay", new Box(100, 100, 400, 300), false, false, false);
        Assert.True(FullscreenScan.Covered(new[] { overlay, Game(Mon1) }, Mon1));
    }

    [Fact] public void IgnorableWindowsAreSkipped()
    {
        var ghost = new ScanWindow("Ghost", Mon1, false, false, true);
        Assert.True(FullscreenScan.Covered(new[] { ghost, Game(Mon1) }, Mon1));
    }

    [Fact] public void BigNormalWindowOnTopMeansGameIsBehindIt() =>
        Assert.False(FullscreenScan.Covered(new[] { Chrome(new Box(0, 0, 2560, 1400)), Game(Mon1) }, Mon1));

    [Fact] public void AltEnterToWindowedGameIsNotFullscreen() =>
        Assert.False(FullscreenScan.Covered(new[] { new ScanWindow("UnrealWindow", new Box(320, 180, 2240, 1260), false, true, false) }, Mon1));

    [Fact] public void DesktopReachedFirstMeansNothingCovers() =>
        Assert.False(FullscreenScan.Covered(new[] { new ScanWindow("WorkerW", Mon1, false, false, false), Game(Mon1) }, Mon1));

    [Fact] public void TaskbarAndShellSurfacesAreSkipped() =>
        Assert.True(FullscreenScan.Covered(new[] { new ScanWindow("Shell_TrayWnd", new Box(0, 1400, 2560, 1440), false, false, false), Game(Mon1) }, Mon1));

    [Fact] public void NinetyEightPercentBoundary()
    {
        // 2560x1440 monitor: 98% of the area is covered by a window 2560 wide and 1411 high (1411/1440 = 97.99% -> not enough)
        Assert.False(FullscreenScan.Covered(new[] { Game(new Box(0, 0, 2560, 1411)) }, Mon1));
        Assert.True(FullscreenScan.Covered(new[] { Game(new Box(0, 0, 2560, 1412)) }, Mon1));
    }

    [Fact] public void EmptyMonitorNeverCovered() => Assert.False(FullscreenScan.Covered(new[] { Game(Mon1) }, new Box(0, 0, 0, 0)));
}

public class FullscreenDecisionTests
{
    [Fact] public void ScanAloneHides() => Assert.True(FullscreenDecision.Hides(false, true, false, false, false));
    [Fact] public void ScanBeatsDesktopForegroundOnOtherMonitor() => Assert.True(FullscreenDecision.Hides(false, true, false, false, true));
    [Fact] public void DesktopForegroundShows() => Assert.False(FullscreenDecision.Hides(false, false, true, true, true));
    [Fact] public void ForegroundCoverHides() => Assert.True(FullscreenDecision.Hides(true, false, false, false, false));
    [Fact] public void ExplorerFlagOnlyTrustedOnSingleMonitor()
    {
        Assert.True(FullscreenDecision.Hides(false, false, true, true, false));
        Assert.False(FullscreenDecision.Hides(false, false, true, false, false));
    }
    [Fact] public void NothingNothingShows() => Assert.False(FullscreenDecision.Hides(false, false, false, true, false));
    [Fact] public void PollsFasterWhenVisible() => Assert.True(FullscreenDecision.PollIntervalMs(false) < FullscreenDecision.PollIntervalMs(true));
}

public class MenuActionsTests
{
    [Theory]
    [InlineData("Ctrl+X", 0x300u)] [InlineData("Ctrl+C", 0x301u)] [InlineData("Ctrl+V", 0x302u)]
    [InlineData("Ctrl+Z", 0x304u)] [InlineData("ctrl + c", 0x301u)] [InlineData("Ctrl+S", 0u)] [InlineData(null, 0u)]
    public void EditMessages(string? shortcut, uint expected) => Assert.Equal(expected, MenuActions.EditMessage(shortcut));

    [Fact] public void SelectAllIsEmSetSel() => Assert.Equal(MenuActions.EmSetSel, MenuActions.EditMessage("Ctrl+A"));

    [Theory]
    [InlineData("Edit", true)] [InlineData("RichEdit20W", true)] [InlineData("Scintilla", true)]
    [InlineData("Chrome_WidgetWin_1", false)] [InlineData("", false)] [InlineData(null, false)]
    public void ClassesThatUnderstandEditMessages(string? cls, bool expected) => Assert.Equal(expected, MenuActions.UnderstandsEditMessages(cls));

    [Fact] public void ReadyOnceForegroundOrTimeout()
    {
        Assert.True(MenuActions.ReadyToSend(true, 0));
        Assert.False(MenuActions.ReadyToSend(false, 100));
        Assert.True(MenuActions.ReadyToSend(false, MenuActions.ActivateWaitMs));
    }

    [Fact] public void AboutLinesSkipEmptyAndShowElevation()
    {
        var a = new AboutInfo("App", "1.0", null, "", @"C:\x\app.exe", null, 42, true);
        var lines = a.Lines();
        Assert.Contains(lines, l => l.Label == "Sürüm" && l.Value == "1.0");
        Assert.DoesNotContain(lines, l => l.Label == "Yayıncı" || l.Label == "Açıklama");
        Assert.Contains(lines, l => l.Label == "Süreç" && l.Value.Contains("yönetici"));
    }

    [Fact] public void AboutRevealRules()
    {
        var ok = new AboutInfo("A", null, null, null, @"C:\a.exe", null, 1, false);
        Assert.True(ok.CanReveal(_ => true));
        Assert.Null(ok.WhyNoLocation(_ => true));
        Assert.Contains("yerinde değil", ok.WhyNoLocation(_ => false));
        var none = new AboutInfo("A", null, null, null, null, null, 1, false);
        Assert.False(none.CanReveal(_ => true));
        Assert.Contains("Mağaza", none.WhyNoLocation(_ => true));
        var admin = new AboutInfo("A", null, null, null, null, null, 1, true);
        Assert.Contains("yönetici", admin.WhyNoLocation(_ => true));
    }

    [Fact] public void AppMenuHasWorkingAboutAndReveal()
    {
        var all = GenericMenus.AppMenu("Not Defteri").Items.ToList();
        Assert.Contains(all, e => e.Command == MenuCommand.About);
        Assert.Contains(all, e => e.Command == MenuCommand.Reveal);
    }

    [Theory] [InlineData(0x041F, "TR")] [InlineData(0x0409, "EN")] [InlineData(0x0407, "DE")]
    public void InputLanguageShortNames(int id, string code) => Assert.Equal(code, InputLanguage.Short(id));

    [Fact] public void VolumeStepsByTwoPercentAndClamps()
    {
        Assert.Equal(0.52, VolumeStep.Apply(0.50, 120));
        Assert.Equal(0.48, VolumeStep.Apply(0.50, -120));
        Assert.Equal(1.0, VolumeStep.Apply(0.99, 240));
        Assert.Equal(0.0, VolumeStep.Apply(0.01, -240));
    }

    [Fact] public void OpenWindowsGroupByAppAndLabel()
    {
        var wins = new[]
        {
            new OpenWindow(1, "chrome", "Chrome", "Google", false, true),
            new OpenWindow(2, "code", "Code", "", true, false),
            new OpenWindow(3, "chrome", "Chrome", "YouTube", false, false),
        };
        var g = OpenWindowList.Group(wins);
        Assert.Equal(2, g.Count);
        Assert.Equal("Chrome", g[0].AppName);
        Assert.Equal(2, g[0].Windows.Count);
        Assert.Equal("Code  (küçültülmüş)", OpenWindowList.Label(wins[1]));
        Assert.EndsWith("…", OpenWindowList.Label(new OpenWindow(4, "x", "X", new string('a', 100), false, false), 20));
    }
}

public class SettingsCatalogTests
{
    [Theory]
    [InlineData("bluetooth", "ms-settings:bluetooth")]
    [InlineData("ses", "ms-settings:sound")]
    [InlineData("wifi", "ms-settings:network-wifi")]
    [InlineData("ekran", "ms-settings:display")]
    public void FindsCommonPages(string query, string uri) => Assert.Contains(SettingsCatalog.Find(query, 6), e => e.Uri == uri);

    [Fact] public void KeywordsMatchToo() => Assert.Contains(SettingsCatalog.Find("çözünürlük", 6), e => e.Uri == "ms-settings:display");
    [Fact] public void NoDuplicateUris() => Assert.Equal(SettingsCatalog.All.Length, SettingsCatalog.All.Select(e => e.Uri).Distinct().Count());
    [Fact] public void BlankQueryGivesNothing() => Assert.Empty(SettingsCatalog.Find("  ", 5));
    [Fact] public void AllUrisAreMsSettings() => Assert.All(SettingsCatalog.All, e => Assert.True(e.Uri.StartsWith("ms-settings:") || e.Uri == "windowsdefender:"));
}

public class StartSearchTests
{
    static readonly string[] StartRoots = { @"C:\ProgramData\Microsoft\Windows\Start Menu", @"C:\Users\K\AppData\Roaming\Microsoft\Windows\Start Menu" };

    [Theory]
    [InlineData(@"C:\Users\K\Documents\rapor.docx", true)]
    [InlineData(@"D:\Arsiv\notlar.txt", true)]
    [InlineData(@"C:\ProgramData\Microsoft\Windows\Start Menu\Programs\Word.lnk", false)]
    [InlineData(@"C:\Users\K\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\x.lnk", false)]
    [InlineData(@"C:\$Recycle.Bin\S-1\x.txt", false)]
    [InlineData(@"C:\Users\K\AppData\Local\Temp\a.tmp", false)]
    [InlineData(@"C:\Program Files\WindowsApps\x\y.dll", false)]
    [InlineData(@"C:\Users\K\Desktop\desktop.ini", false)]
    [InlineData("", false)]
    public void ShowAsFile(string path, bool expected) => Assert.Equal(expected, StartSearch.ShowAsFile(path, StartRoots));

    [Fact] public void SecondaryComesAfterAndDedupes()
    {
        var a = new QuickHit(HitKind.File, "a", "", @"C:\a.txt");
        var b = new QuickHit(HitKind.File, "b", "", @"D:\b.txt");
        var dupA = new QuickHit(HitKind.File, "a", "", @"c:\A.TXT");
        var r = StartSearch.AppendSecondary(new[] { a }, new[] { dupA, b }, 8);
        Assert.Equal(new[] { a, b }, r);
    }

    [Fact] public void SecondaryRespectsTake()
    {
        var p = Enumerable.Range(0, 3).Select(i => new QuickHit(HitKind.File, "p" + i, "", @"C:\p" + i)).ToList();
        var s = Enumerable.Range(0, 10).Select(i => new QuickHit(HitKind.File, "s" + i, "", @"D:\s" + i)).ToList();
        Assert.Equal(5, StartSearch.AppendSecondary(p, s, 5).Count);
        Assert.Equal(3, StartSearch.AppendSecondary(p, s, 3).Count);
    }

    [Theory]
    [InlineData("file:C:/Users/K/a b.txt", @"C:\Users\K\a b.txt")]
    [InlineData(@"C:\x\y.txt", @"C:\x\y.txt")]
    [InlineData("", "")]
    public void ToFilePath(string input, string expected) => Assert.Equal(expected, StartSearch.ToFilePath(input));

    [Fact] public void DistinctAppsKeepsFirstName()
    {
        var r = StartSearch.DistinctApps(new[] { ("Word", "t1"), ("word", "t2"), ("Excel", "t3"), (" ", "t4") });
        Assert.Equal(new[] { "Word", "Excel" }, r.Select(x => x.Name));
    }
}
