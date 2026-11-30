using System;
using System.Diagnostics;
using KutiDock.Core;
using Xunit;
using Xunit.Abstractions;

namespace KutiDock.Tests;

/// <summary>
/// 1.7.4: Apple Liquid Glass mercek haritası, kırılma, kromatik dağılma, hap geçişi, bulanıklık ve yakalama takvimi testleri.
/// </summary>
public class V174Tests
{
    readonly ITestOutputHelper _out;

    public V174Tests(ITestOutputHelper output) => _out = output;

    [Fact]
    public void LensMap_DisplacementZeroAtCentre_MaxNearRim_PointsInward_AndSymmetric()
    {
        const int w = 240, h = 64;
        const double r = 16.0;
        var map = LensMap.Build(w, h, r, LiquidGlassParams.Default);

        // Merkezde kırılma ≈ 0 (bezel = 0.42 * 64 = 26.88 < 32)
        int cx = w / 2, cy = h / 2;
        int cIdx = cy * w + cx;
        Assert.Equal(0f, map.Dx[cIdx], 3);
        Assert.Equal(0f, map.Dy[cIdx], 3);

        // Kenarda (y = 0) en büyük, orta kenarda (y = 8) daha küçük, merkezde 0
        int rimIdx = 0 * w + cx;
        int topIdx = 2 * w + cx;
        int midIdx = 12 * w + cx;
        double rimMag = Math.Sqrt(map.Dx[rimIdx] * map.Dx[rimIdx] + map.Dy[rimIdx] * map.Dy[rimIdx]);
        double topMag = Math.Sqrt(map.Dx[topIdx] * map.Dx[topIdx] + map.Dy[topIdx] * map.Dy[topIdx]);
        double midMag = Math.Sqrt(map.Dx[midIdx] * map.Dx[midIdx] + map.Dy[midIdx] * map.Dy[midIdx]);
        Assert.True(rimMag > topMag && topMag > midMag && midMag > 0,
            $"Kırılma kenardan merkeze azalmalı: rim={rimMag}, top={topMag}, mid={midMag}");
        // Üst kenarın dış normali (0, -1): içeri yön (+Y) -> dot(d, n_out) < 0
        Assert.True(-map.Dy[topIdx] < 0, $"Üst kenarda yer değiştirme içeri (+Y) olmalı: dy={map.Dy[topIdx]}");

        // Sol kenara yakın piksel (x = 2, y = cy): dış normal (-1, 0) -> içeri yön (+X) -> dot(d, n_out) < 0
        int leftIdx = cy * w + 2;
        Assert.True(-map.Dx[leftIdx] < 0, $"Sol kenarda yer değiştirme içeri (+X) olmalı: dx={map.Dx[leftIdx]}");

        // Sol/sağ yatay simetri
        for (int y = 0; y < h; y += 5)
        {
            for (int x = 0; x < w / 2; x += 7)
            {
                int l = y * w + x;
                int ri = y * w + (w - 1 - x);
                Assert.Equal(map.Cover[l], map.Cover[ri]);
                Assert.Equal(-map.Dx[l], map.Dx[ri], 2);
                Assert.Equal(map.Dy[l], map.Dy[ri], 2);
            }
        }

        // Merkez kapsamı 255, sürekli köşe dışındaki piksel (0, 0) kapsamı 0
        Assert.Equal(255, map.Cover[cIdx]);
        Assert.Equal(0, map.Cover[0]);
        Assert.Equal(0, map.Cover[w - 1]);
        Assert.Equal(0, map.Cover[(h - 1) * w]);
        Assert.Equal(0, map.Cover[h * w - 1]);

        // Sürekli köşe (squircle) eğrisinin hemen dışındaki bir köşe pikseli de 0 olmalı
        // ContinuousCorner r=16 için köşe (0,0) yakınındaki (2,2) noktası eğrinin dışındadır
        Assert.Equal(0, map.Cover[2 * w + 2]);
    }

    [Fact]
    public void LensMap_Specular_TopLeftBrighterThanBottomRight_AndCentreZero()
    {
        const int w = 200, h = 64;
        var map = LensMap.Build(w, h, 16.0, LiquidGlassParams.Default);

        int centreSpec = map.Specular[(h / 2) * w + (w / 2)];
        Assert.Equal(0, centreSpec);

        // Üst kenar (y = 0, x = w/2) ve alt kenar (y = h-1, x = w/2)
        int topSpec = map.Specular[0 * w + (w / 2)];
        int botSpec = map.Specular[(h - 1) * w + (w / 2)];
        Assert.True(topSpec > botSpec, $"Üst kenar parlaması ({topSpec}) alt kenardan ({botSpec}) parlak olmalı");
        Assert.True(botSpec > 0, $"Alt kenar parlaması > 0 olmalı, ölçülen={botSpec}");

        // Sol kenar (x = 0, y = h/2) ve sağ kenar (x = w-1, y = h/2)
        int leftSpec = map.Specular[(h / 2) * w + 0];
        int rightSpec = map.Specular[(h / 2) * w + (w - 1)];
        Assert.True(leftSpec > rightSpec, $"Sol kenar ({leftSpec}) sağ kenardan ({rightSpec}) parlak olmalı");
        Assert.True(rightSpec > 0);
    }

    [Fact]
    public void Render_UniformBlack_StaysDarkAtCentre()
    {
        const int w = 160, h = 64;
        var map = LensMap.Build(w, h, 16.0, LiquidGlassParams.Default);
        var src = new byte[w * h * 4];
        var dst = new byte[w * h * 4];

        double lum = LiquidGlass.MeanLuminance(src, w, h);
        LiquidGlass.Render(src, w, h, 0, 0, map, LiquidGlassParams.Default, lum, dst);

        int ci = ((h / 2) * w + (w / 2)) * 4;
        Assert.Equal(255, dst[ci + 3]);
        Assert.True(dst[ci] < 30 && dst[ci + 1] < 30 && dst[ci + 2] < 30,
            $"Siyah kaynak merkezde koyu kalmalı (<30): B={dst[ci]}, G={dst[ci + 1]}, R={dst[ci + 2]}");
    }

    [Fact]
    public void Render_UniformColour_PreservesHueAndBoostsSaturation()
    {
        const int w = 160, h = 64;
        var map = LensMap.Build(w, h, 16.0, LiquidGlassParams.Default);
        var src = new byte[w * h * 4];
        const byte b0 = 80, g0 = 120, r0 = 160;
        for (int i = 0; i < src.Length; i += 4)
        {
            src[i] = b0; src[i + 1] = g0; src[i + 2] = r0; src[i + 3] = 255;
        }
        var dst = new byte[w * h * 4];

        double lum = LiquidGlass.MeanLuminance(src, w, h);
        LiquidGlass.Render(src, w, h, 0, 0, map, LiquidGlassParams.Default, lum, dst);

        int ci = ((h / 2) * w + (w / 2)) * 4;
        byte b = dst[ci], g = dst[ci + 1], r = dst[ci + 2];

        // Sıralama ve göreli ton korunur (R > G > B ve R-G ≈ G-B)
        Assert.True(r > g && g > b, $"Renk sırası korunmalı: R={r}, G={g}, B={b}");
        Assert.InRange(Math.Abs((r - g) - (g - b)), 0, 2);
        // Doygunluk artar (R - B başlangıçtaki 80'den büyük)
        Assert.True(r - b > r0 - b0, $"Doygunluk artmalı: R-B={r - b} <= {r0 - b0}");
    }

    [Fact]
    public void Render_VerticalEdgeNearRim_ProducesChromaticDispersion()
    {
        const int w = 160, h = 64;
        var map = LensMap.Build(w, h, 16.0, LiquidGlassParams.Default);
        var src = new byte[w * h * 4];

        // Sol kenar merceği (x = 4..30) içeri doğru örnekler; x = 14'te keskin dikey beyaz kenar
        for (int y = 0; y < h; y++)
        {
            for (int x = 14; x < w; x++)
            {
                int i = (y * w + x) * 4;
                src[i] = 240; src[i + 1] = 240; src[i + 2] = 240; src[i + 3] = 255;
            }
        }
        var dst = new byte[w * h * 4];
        double lum = LiquidGlass.MeanLuminance(src, w, h);
        LiquidGlass.Render(src, w, h, 0, 0, map, LiquidGlassParams.Default, lum, dst);

        // Sol kenar yakınında R (1+chroma) ile B (1-chroma) farklı örneklenir
        bool foundDispersion = false;
        int yMid = h / 2;
        for (int x = 1; x < 16; x++)
        {
            int i = (yMid * w + x) * 4;
            if (Math.Abs(dst[i + 2] - dst[i]) >= 3)
            {
                foundDispersion = true;
                break;
            }
        }
        Assert.True(foundDispersion, "Kenar yakınında keskin dikey geçiş R≠B kromatik dağılma üretmelidir");
    }

    [Fact]
    public void Render_PillPass_AltersPixelsOnlyInsidePillBounds()
    {
        const int w = 240, h = 64;
        var pill = new GlassRect(40, 8, 90, 48, 16.0);
        var mapNoPill = LensMap.Build(w, h, 16.0, LiquidGlassParams.Default);
        var mapWithPill = LensMap.Build(w, h, 16.0, LiquidGlassParams.Default, new[] { pill });

        var src = new byte[w * h * 4];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = (y * w + x) * 4;
                src[i] = (byte)((x * 3 + y) & 255);
                src[i + 1] = (byte)((x + y * 5) & 255);
                src[i + 2] = (byte)((x * 7 + y * 2) & 255);
                src[i + 3] = 255;
            }
        }

        var dstA = new byte[w * h * 4];
        var dstB = new byte[w * h * 4];
        double lum = LiquidGlass.MeanLuminance(src, w, h);
        LiquidGlass.Render(src, w, h, 0, 0, mapNoPill, LiquidGlassParams.Default, lum, dstA);
        LiquidGlass.Render(src, w, h, 0, 0, mapWithPill, LiquidGlassParams.Default, lum, dstB);

        int diffInside = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool inside = x >= pill.X && x < pill.X + pill.W && y >= pill.Y && y < pill.Y + pill.H;
                int i = (y * w + x) * 4;
                bool same = dstA[i] == dstB[i] && dstA[i + 1] == dstB[i + 1] && dstA[i + 2] == dstB[i + 2] && dstA[i + 3] == dstB[i + 3];
                if (!inside)
                    Assert.True(same, $"Hap sınırları dışındaki piksel değişti: ({x},{y})");
                else if (!same)
                    diffInside++;
            }
        }
        Assert.True(diffInside > 50, "Hap sınırları içindeki pikseller işlenmeliydi");
    }

    [Fact]
    public void BoxBlurBgra_KeepsUniformImageUnchanged()
    {
        const int w = 64, h = 32;
        var img = new byte[w * h * 4];
        for (int i = 0; i < img.Length; i += 4)
        {
            img[i] = 37; img[i + 1] = 142; img[i + 2] = 219; img[i + 3] = 255;
        }
        var expected = (byte[])img.Clone();
        var scratch = new byte[img.Length];

        LiquidGlass.BoxBlurBgra(img, w, h, 2, scratch);

        Assert.Equal(expected, img);
    }

    [Fact]
    public void Checksum_ChangesWhenOneSampledPixelChanges()
    {
        var buf = new byte[128 * 4];
        ulong a = LiquidGlass.Checksum(buf, step: 7);
        buf[7 * 4 + 1] = 42;
        ulong b = LiquidGlass.Checksum(buf, step: 7);
        Assert.NotEqual(a, b);
    }

    [Theory]
    [InlineData(false, false, 0.0, -1)]
    [InlineData(false, true, 0.0, -1)]
    [InlineData(true, true, 5.0, 33)]
    [InlineData(true, false, 0.5, 66)]
    [InlineData(true, false, 1.99, 66)]
    [InlineData(true, false, 2.0, 250)]
    [InlineData(true, false, 10.0, 250)]
    public void CaptureSchedule_NextDelayMs_MatchesSpec(bool visible, bool moving, double sec, int expected)
    {
        Assert.Equal(expected, CaptureSchedule.NextDelayMs(visible, moving, sec));
    }

    [Fact]
    public void DarkFromRegistryValue_OnlyIntOneMeansLight()
    {
        Assert.True(LiquidGlass.DarkFromRegistryValue(null));
        Assert.True(LiquidGlass.DarkFromRegistryValue(0));
        Assert.False(LiquidGlass.DarkFromRegistryValue(1));
        Assert.True(LiquidGlass.DarkFromRegistryValue("x"));
        Assert.True(LiquidGlass.DarkFromRegistryValue("1"));
    }

    [Fact]
    public void PerfSmoke_Render2240x64_Under25MsAverage()
    {
        const int w = 2240, h = 64, margin = 6;
        int sw = w + margin * 2, sh = h + margin * 2;
        var pills = new[]
        {
            new GlassRect(1500, 8, 80, 48, 16),
            new GlassRect(1600, 8, 120, 48, 16),
            new GlassRect(1750, 8, 140, 48, 16),
            new GlassRect(1910, 8, 180, 48, 16),
        };
        var map = LensMap.Build(w, h, 16.0, LiquidGlassParams.Default, pills);
        var src = new byte[sw * sh * 4];
        for (int i = 0; i < src.Length; i += 4)
        {
            src[i] = (byte)(i & 255);
            src[i + 1] = (byte)((i * 3) & 255);
            src[i + 2] = (byte)((i * 5) & 255);
            src[i + 3] = 255;
        }
        var dst = new byte[w * h * 4];
        double lum = LiquidGlass.MeanLuminance(src, sw, sh);

        // Isınma
        LiquidGlass.Render(src, sw, sh, margin, margin, map, LiquidGlassParams.Default, lum, dst);

        const int runs = 10;
        var swClock = Stopwatch.StartNew();
        for (int i = 0; i < runs; i++)
            LiquidGlass.Render(src, sw, sh, margin, margin, map, LiquidGlassParams.Default, lum, dst);
        swClock.Stop();

        double avgMs = swClock.Elapsed.TotalMilliseconds / runs;
        _out.WriteLine($"Render 2240x64 ortalama (10 koşu): {avgMs:0.00} ms");
        Assert.True(avgMs < 25.0, $"Render çok yavaş: {avgMs:0.00} ms");
    }
}
