using KutiDock.Core;
using Xunit;

namespace KutiDock.Tests;

/// <summary>
/// 1.7.3: "Cam" stili Apple malzeme parametreleri, AABBGGRR paketleme, gren üretimi ve sistem koyu tema tespiti testleri.
/// </summary>
public class V173Tests
{
    [Fact]
    public void AccentGradientColor_PacksAsAaBbGgRr()
    {
        Assert.Equal(0x44332211, GlassMaterial.AccentGradientColor(new Rgba(0x11, 0x22, 0x33, 0x44)));
        Assert.Equal(unchecked((int)0xAA332211u), GlassMaterial.AccentGradientColor(new Rgba(0x11, 0x22, 0x33, 0xAA)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void For_ValuesAreInExpectedRanges(bool dark)
    {
        var spec = GlassMaterial.For(dark);

        Assert.Equal(dark, spec.Dark);
        Assert.InRange(spec.Tint.A, (byte)0x40, (byte)0x80);
        Assert.True(spec.Highlight > spec.SpecularTop);
        Assert.True(spec.SpecularTop > spec.SpecularBottom);
        Assert.True(spec.SpecularBottom > 0);
        Assert.InRange(spec.HighlightEnd, 0.1, 0.9);
        Assert.InRange(spec.ShadeStart, 0.1, 0.95);
        Assert.InRange(spec.Hairline, 0.05, 0.5);
        Assert.InRange(spec.Shade, 0.01, 0.3);
        Assert.InRange(spec.GrainOpacity, 0.01, 0.1);
        Assert.Equal(64, spec.GrainTileSize);
        Assert.True(spec.TileTop > spec.TileBottom);
        Assert.True(spec.TileBorderTop > spec.TileBorderBottom);
    }

    [Fact]
    public void For_LightHighlightIsStrongerThanDarkHighlight()
    {
        var dark = GlassMaterial.For(true);
        var light = GlassMaterial.For(false);

        Assert.True(light.Highlight > dark.Highlight);
        Assert.True(light.SpecularTop > dark.SpecularTop);
    }

    [Fact]
    public void Grain_IsDeterministicLengthSizeSquaredAndCenteredAround128()
    {
        const int size = 64;
        var a = GlassMaterial.Grain(size, 7);
        var b = GlassMaterial.Grain(size, 7);
        var other = GlassMaterial.Grain(size, 8);

        Assert.Equal(size * size, a.Length);
        Assert.Equal(a, b);
        Assert.NotEqual(a, other);

        double sum = 0;
        byte min = 255, max = 0;
        foreach (byte v in a)
        {
            sum += v;
            if (v < min) min = v;
            if (v > max) max = v;
        }
        double mean = sum / a.Length;

        Assert.InRange(mean, 128.0 - 6.0, 128.0 + 6.0);
        Assert.True(min >= 60, $"Beklenenden düşük gren değeri: {min}");
        Assert.True(max <= 196, $"Beklenenden yüksek gren değeri: {max}");
    }

    [Fact]
    public void DarkFromRegistryValue_OnlyIntOneMeansLight()
    {
        Assert.True(GlassMaterial.DarkFromRegistryValue(null));
        Assert.True(GlassMaterial.DarkFromRegistryValue(0));
        Assert.False(GlassMaterial.DarkFromRegistryValue(1));
        Assert.True(GlassMaterial.DarkFromRegistryValue("x"));
        Assert.True(GlassMaterial.DarkFromRegistryValue("1"));
    }
}
