using KutiDock.Core;
using Xunit;

namespace KutiDock.Tests;

/// <summary>
/// 1.7.2: değişken yuva boyutlu DockSpread, uç ayırma (Reserve), FrameCheck.AcceptFrame,
/// PaintTimeoutMs ve tarayıcı sürecinde freshLaunch Genie kuralları testleri.
/// </summary>
public class V172Tests
{
    [Fact]
    public void DockSpread_SizesOverloadMatchesOldOverloadForEqualSizes()
    {
        var scales = new[] { 1.0, 1.15, 1.57, 1.32, 1.05, 1.0 };
        double pitch = 48.0;
        var sizes = Enumerable.Repeat(pitch, scales.Length).ToArray();

        var oldOffs = DockSpread.Offsets(scales, pitch, DockSpread.Classic);
        var newOffs = DockSpread.Offsets(scales, sizes, DockSpread.Classic);

        Assert.Equal(oldOffs.Length, newOffs.Length);
        for (int i = 0; i < oldOffs.Length; i++)
            Assert.Equal(oldOffs[i], newOffs[i], 12);
    }

    [Fact]
    public void DockSpread_AllOnesGiveZerosForMixedSizes()
    {
        var scales = new[] { 1.0, 1.0, 1.0, 1.0 };
        var sizes = new[] { 54.0, 42.0, 54.0, 42.0 };

        var offs = DockSpread.Offsets(scales, sizes, DockSpread.Classic);

        Assert.All(offs, o => Assert.Equal(0.0, o, 12));
    }

    [Fact]
    public void DockSpread_FactorOneAdjacentMixedTilesTouchExactly()
    {
        var scales = new[] { 1.0, 1.22, 1.57, 1.35, 1.12, 1.0 };
        var sizes = new[] { 54.0, 42.0, 54.0, 42.0, 42.0, 54.0 };
        var offs = DockSpread.Offsets(scales, sizes, factor: 1.0);

        // Yerleşim merkezleri c_0 = size_0 / 2, c_{i+1} = c_i + (size_i + size_{i+1}) / 2
        var centers = new double[sizes.Length];
        centers[0] = sizes[0] / 2.0;
        for (int i = 1; i < sizes.Length; i++)
            centers[i] = centers[i - 1] + (sizes[i - 1] + sizes[i]) / 2.0;

        for (int i = 0; i < scales.Length - 1; i++)
        {
            double dist = (centers[i + 1] + offs[i + 1]) - (centers[i] + offs[i]);
            double expected = (scales[i] * sizes[i] + scales[i + 1] * sizes[i + 1]) / 2.0;
            Assert.Equal(expected, dist, 10);
        }
    }

    [Theory]
    [InlineData(new[] { 1.0, 1.4, 1.57, 1.2, 1.0 }, new[] { 54.0, 42.0, 54.0, 42.0, 54.0 })]
    [InlineData(new[] { 1.5, 1.5, 1.5, 1.5 }, new[] { 42.0, 54.0, 42.0, 54.0 })]
    [InlineData(new[] { 1.0, 1.01, 1.9, 1.01, 1.0 }, new[] { 50.0, 60.0, 40.0, 55.0, 45.0 })]
    public void DockSpread_OffsetsMonotonicNonDecreasingWhenScalesAtLeastOne(double[] scales, double[] sizes)
    {
        var offs = DockSpread.Offsets(scales, sizes, DockSpread.Classic);
        for (int i = 0; i < offs.Length - 1; i++)
            Assert.True(offs[i + 1] >= offs[i] - 1e-12, $"Azalma tespit edildi: off[{i}]={offs[i]} > off[{i + 1}]={offs[i + 1]}");
    }

    [Fact]
    public void DockSpread_Reserve_PositiveClassicAndZeroWhenNoGrow()
    {
        double classic = DockSpread.Reserve(Magnify.ClassicIcon, Magnify.ClassicMax, 54, DockSpread.Classic);
        Assert.True(classic > 0);
        Assert.Equal(0.0, DockSpread.Reserve(Magnify.ClassicIcon, Magnify.ClassicIcon, 54, DockSpread.Classic), 12);
    }

    [Fact]
    public void DockSpread_Reserve_CoversEndOffsetsOnRandomRows()
    {
        var rng = new Random(172);
        double icon = Magnify.ClassicIcon, max = Magnify.ClassicMax, pitch = 54, factor = DockSpread.Classic;
        double reserve = DockSpread.Reserve(icon, max, pitch, factor);

        for (int trial = 0; trial < 20; trial++)
        {
            int count = rng.Next(4, 20);
            double cursor = rng.NextDouble() * count * pitch;
            var scales = new double[count];
            for (int i = 0; i < count; i++)
                scales[i] = Magnify.Scale(cursor - (i + 0.5) * pitch, icon, max, 1);

            var offs = DockSpread.Offsets(scales, pitch, factor);
            Assert.True(Math.Abs(offs[0]) <= reserve + 1e-9, $"Baş yuva taştı: |{offs[0]:F2}| > {reserve}");
            Assert.True(Math.Abs(offs[^1]) <= reserve + 1e-9, $"Son yuva taştı: |{offs[^1]:F2}| > {reserve}");
        }
    }

    [Fact]
    public void LaunchGeniePolicy_PaintTimeoutIsAtLeast4000()
    {
        Assert.True(LaunchGeniePolicy.PaintTimeoutMs >= 4000);
    }

    [Fact]
    public void FrameCheck_AcceptFrame_RespectsBlackUniformTwoColorAndRich()
    {
        int w = 96, h = 72;
        var black = new uint[w * h];
        var white = Enumerable.Repeat(0xFFFFFFFFu, w * h).ToArray();

        // Siyah ve tek renk kare hiçbir sürede kabul edilmez
        foreach (double ms in new[] { 0.0, 100.0, 700.0, 800.0, 5000.0 })
        {
            Assert.False(FrameCheck.AcceptFrame(black, w, h, ms));
            Assert.False(FrameCheck.AcceptFrame(white, w, h, ms));
        }

        // 2 renkli kare (ör. çoğunluğu beyaz yeni sekme + koyu çubuk): 100 ms'de ret, 800 ms'de kabul
        var twoColor = Enumerable.Repeat(0xFFFFFFFFu, w * h).ToArray();
        for (int y = 0; y < h / 4; y++)
            for (int x = 0; x < w; x++)
                twoColor[y * w + x] = 0xFF101010u;

        Assert.False(FrameCheck.AcceptFrame(twoColor, w, h, 100));
        Assert.True(FrameCheck.AcceptFrame(twoColor, w, h, 800));

        // Zengin içerik: 0 ms'de hemen kabul
        var rich = new uint[w * h];
        for (int i = 0; i < rich.Length; i++)
            rich[i] = 0xFF000000u | (uint)((i * 2654435761u) & 0xFFFFFF);
        Assert.True(FrameCheck.AcceptFrame(rich, w, h, 0));
    }

    [Fact]
    public void LaunchGeniePolicy_AlreadyPlayed_FreshLaunchIgnoresLongProcessRuleButKeepsCooldown()
    {
        var t0 = new DateTime(2026, 12, 1, 1, 0, 0, DateTimeKind.Utc);
        const string chrome = @"c:\program files\google\chrome\application\chrome.exe";
        var played = new[] { new LaunchGeniePolicy.LaunchPlay(chrome, 4242, t0) };

        // Aynı süreçte arka planda kalıp 1 dk sonra dock'tan ilk pencere açılınca freshLaunch=true ile izin verilir
        Assert.False(LaunchGeniePolicy.AlreadyPlayed(played, chrome, 4242, t0.AddMinutes(1), freshLaunch: true));
        // 4 sn'lik kısa bekleme içinde ise çift tetik engellenir
        Assert.True(LaunchGeniePolicy.AlreadyPlayed(played, chrome, 4242, t0.AddSeconds(3), freshLaunch: true));
        // freshLaunch=false iken 12 saatlik süreç kuralı hâlâ geçerli
        Assert.True(LaunchGeniePolicy.AlreadyPlayed(played, chrome, 4242, t0.AddMinutes(1), freshLaunch: false));
    }
}
