using KutiDock.Core;
using Xunit;

namespace KutiDock.Tests;

/// <summary>
/// 1.7.5 ("Cam"): DockMaterial belirtimleri, saydamlık kapalıyken opak yedek,
/// kontrast/parlama değişmezleri, ABGR paketleme ve kayıt defteri ayrıştırıcıları.
/// </summary>
public class V175Tests
{
    [Fact]
    public void For_DarkWithTransparency_MatchesSpec()
    {
        var s = DockMaterial.For(dark: true, transparencyEnabled: true);

        Assert.True(s.Acrylic);
        Assert.Equal(DockMaterial.ToAbgr(0xAD, 30, 30, 32), s.AcrylicTintAbgr);
        Assert.Equal(0x00000000u, s.PlateFillArgb);
        Assert.Equal(0x59000000u, s.HairlineArgb);
        Assert.Equal(0x2EFFFFFFu, s.RimTopArgb);
        Assert.Equal(0x0AFFFFFFu, s.RimBottomArgb);
        Assert.Equal(0x12FFFFFFu, s.TileFillArgb);
        Assert.Equal(0x1FFFFFFFu, s.TileHoverArgb);
        Assert.Equal(0xFFF5F5F7u, s.FgArgb);
        Assert.Equal(0x99F5F5F7u, s.FgDimArgb);
        Assert.Equal(0x33FFFFFFu, s.TrackArgb);
    }

    [Fact]
    public void For_LightWithTransparency_MatchesSpec()
    {
        var s = DockMaterial.For(dark: false, transparencyEnabled: true);

        Assert.True(s.Acrylic);
        Assert.Equal(DockMaterial.ToAbgr(0xBF, 246, 246, 248), s.AcrylicTintAbgr);
        Assert.Equal(0x00000000u, s.PlateFillArgb);
        Assert.Equal(0x1A000000u, s.HairlineArgb);
        Assert.Equal(0x8CFFFFFFu, s.RimTopArgb);
        Assert.Equal(0x26FFFFFFu, s.RimBottomArgb);
        Assert.Equal(0x0D000000u, s.TileFillArgb);
        Assert.Equal(0x17000000u, s.TileHoverArgb);
        Assert.Equal(0xFF1C1C1Eu, s.FgArgb);
        Assert.Equal(0x991C1C1Eu, s.FgDimArgb);
        Assert.Equal(0x1F000000u, s.TrackArgb);
    }

    [Theory]
    [InlineData(true, 0xFF1E1E20u)]
    [InlineData(false, 0xFFECECEEu)]
    public void For_OpaqueMode_DisablesAcrylicAndUsesOpaquePlateFill(bool dark, uint expectedFill)
    {
        var t = DockMaterial.For(dark, transparencyEnabled: true);
        var o = DockMaterial.For(dark, transparencyEnabled: false);

        Assert.False(o.Acrylic);
        Assert.Equal(0xFFu, o.PlateFillArgb >> 24);
        Assert.Equal(expectedFill, o.PlateFillArgb);
        Assert.Equal(t.HairlineArgb, o.HairlineArgb);
        Assert.Equal(t.RimTopArgb, o.RimTopArgb);
        Assert.Equal(t.RimBottomArgb, o.RimBottomArgb);
        Assert.Equal(t.TileFillArgb, o.TileFillArgb);
        Assert.Equal(t.TileHoverArgb, o.TileHoverArgb);
        Assert.Equal(t.FgArgb, o.FgArgb);
        Assert.Equal(t.FgDimArgb, o.FgDimArgb);
        Assert.Equal(t.TrackArgb, o.TrackArgb);
    }

    [Fact]
    public void Invariants_TintAlpha_RimGradient_And_FgLuminance()
    {
        var dark = DockMaterial.For(dark: true, transparencyEnabled: true);
        var light = DockMaterial.For(dark: false, transparencyEnabled: true);

        Assert.True((dark.AcrylicTintAbgr >> 24) >= 0xA0);
        Assert.True((light.AcrylicTintAbgr >> 24) >= 0xB0);

        Assert.True((dark.RimTopArgb >> 24) > (dark.RimBottomArgb >> 24));
        Assert.True((light.RimTopArgb >> 24) > (light.RimBottomArgb >> 24));

        Assert.True(RelativeLuminance(dark.FgArgb) > 0.9);
        Assert.True(RelativeLuminance(light.FgArgb) < 0.15);
    }

    [Fact]
    public void ToAbgr_PacksAlphaBlueGreenRed()
    {
        Assert.Equal(0x12785634u, DockMaterial.ToAbgr(0x12, 0x34, 0x56, 0x78));
        Assert.Equal(0xAD201E1Eu, DockMaterial.ToAbgr(0xAD, 30, 30, 32));
        Assert.Equal(0xBFF8F6F6u, DockMaterial.ToAbgr(0xBF, 246, 246, 248));
    }

    [Fact]
    public void RegistryParsers_HandleMissingAndTypedValues()
    {
        Assert.True(DockMaterial.DarkFromRegistryValue(null));
        Assert.True(DockMaterial.DarkFromRegistryValue(0));
        Assert.False(DockMaterial.DarkFromRegistryValue(1));
        Assert.True(DockMaterial.DarkFromRegistryValue("1"));

        Assert.True(DockMaterial.TransparencyFromRegistryValue(null));
        Assert.True(DockMaterial.TransparencyFromRegistryValue(1));
        Assert.False(DockMaterial.TransparencyFromRegistryValue(0));
        Assert.True(DockMaterial.TransparencyFromRegistryValue("0"));
    }

    static double RelativeLuminance(uint argb)
    {
        static double Lin(byte c)
        {
            double s = c / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        double r = Lin((byte)(argb >> 16));
        double g = Lin((byte)(argb >> 8));
        double b = Lin((byte)argb);
        return 0.2126 * r + 0.7152 * g + 0.0722 * b;
    }
}
