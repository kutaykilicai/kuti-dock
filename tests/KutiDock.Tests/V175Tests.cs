using KutiDock.Core;
using Xunit;

namespace KutiDock.Tests;

/// <summary>
/// 1.7.5 ("Cam"): DockMaterial temel sözleşmesi — akrilik açık, saydamlık kapalıyken opak yedek,
/// kontrast/parlama değişmezleri, ABGR paketleme ve kayıt defteri ayrıştırıcıları (1.7.8 malzeme değerleriyle güncel).
/// </summary>
public class V175Tests
{
    [Fact]
    public void For_DarkWithTransparency_MatchesSpec()
    {
        var s = DockMaterial.For(dark: true, transparencyEnabled: true);

        Assert.True(s.Acrylic);
        Assert.Equal(DockMaterial.ToAbgr(0xC2, 20, 24, 34), s.AcrylicTintAbgr);
        Assert.True(s.PlateFillStops.Length >= 2);
        Assert.All(s.PlateFillStops, stop => Assert.True((stop.Argb >> 24) < 0xFF));
        Assert.Equal(0x66000000u, s.HairlineArgb);
        Assert.Equal(0x80FFFFFFu, s.RimTopArgb);
        Assert.Equal(0x1AFFFFFFu, s.RimBottomArgb);
        Assert.Equal(0x26000000u, s.TileFillArgb);
        Assert.Equal(0x1FFFFFFFu, s.TileHoverArgb);
        Assert.Equal(0xFFFFFFFFu, s.FgArgb);
        Assert.Equal(0xCCFFFFFFu, s.FgDimArgb);
        Assert.Equal(0x40FFFFFFu, s.TrackArgb);
    }

    [Fact]
    public void For_LightWithTransparency_MatchesSpec()
    {
        var s = DockMaterial.For(dark: false, transparencyEnabled: true);

        Assert.True(s.Acrylic);
        Assert.Equal(DockMaterial.ToAbgr(0xCC, 246, 247, 250), s.AcrylicTintAbgr);
        Assert.True(s.PlateFillStops.Length >= 2);
        Assert.All(s.PlateFillStops, stop => Assert.True((stop.Argb >> 24) < 0xFF));
        Assert.Equal(0x22000000u, s.HairlineArgb);
        Assert.Equal(0xE6FFFFFFu, s.RimTopArgb);
        Assert.Equal(0x40FFFFFFu, s.RimBottomArgb);
        Assert.Equal(0x0F000000u, s.TileFillArgb);
        Assert.Equal(0x1A000000u, s.TileHoverArgb);
        Assert.Equal(0xFF1C1C1Eu, s.FgArgb);
        Assert.Equal(0xCC1C1C1Eu, s.FgDimArgb);
        Assert.Equal(0x24000000u, s.TrackArgb);
    }

    [Theory]
    [InlineData(true, 0xFF1C1E24u)]
    [InlineData(false, 0xFFEEF0F4u)]
    public void For_OpaqueMode_DisablesAcrylicAndUsesOpaquePlateFill(bool dark, uint expectedFill)
    {
        var t = DockMaterial.For(dark, transparencyEnabled: true);
        var o = DockMaterial.For(dark, transparencyEnabled: false);

        Assert.False(o.Acrylic);
        Assert.Equal(0u, o.AcrylicTintAbgr);
        Assert.NotEmpty(o.PlateFillStops);
        Assert.All(o.PlateFillStops, stop =>
        {
            Assert.Equal(0xFFu, stop.Argb >> 24);
            Assert.Equal(expectedFill, stop.Argb);
        });
        Assert.Equal(expectedFill, DockMaterial.PopupFillArgb(dark));
        Assert.Equal(t.HairlineArgb, o.HairlineArgb);
        Assert.Equal(t.RimStops, o.RimStops);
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

        Assert.True((dark.AcrylicTintAbgr >> 24) >= 0xB8);
        Assert.True((light.AcrylicTintAbgr >> 24) >= 0xC0);

        Assert.True((dark.RimTopArgb >> 24) > (dark.RimBottomArgb >> 24));
        Assert.True((light.RimTopArgb >> 24) > (light.RimBottomArgb >> 24));

        Assert.True(DockMaterial.RelativeLuminance(dark.FgArgb) > 0.9);
        Assert.True(DockMaterial.RelativeLuminance(light.FgArgb) < 0.15);
    }

    [Fact]
    public void ToAbgr_PacksAlphaBlueGreenRed()
    {
        Assert.Equal(0x12785634u, DockMaterial.ToAbgr(0x12, 0x34, 0x56, 0x78));
        Assert.Equal(0xC2221814u, DockMaterial.ToAbgr(0xC2, 20, 24, 34));
        Assert.Equal(0xCCFAF7F6u, DockMaterial.ToAbgr(0xCC, 246, 247, 250));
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
}
