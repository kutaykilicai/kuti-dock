using KutiDock.Core;
using Xunit;

namespace KutiDock.Tests;

/// <summary>
/// 1.7.8: (A) SlideMath bölge kayması ve görünür plaka geometrisi (otomatik gizleme gri izi kök neden düzeltmesi);
/// (B) "Cam" Apple Liquid Glass malzemesi değerleri, kontrast (WCAG AA/AAA) ve renk yardımcıları.
/// </summary>
public class V178Tests
{
    [Theory]
    [InlineData(DockEdge.Alt, 0.0, 62.0, 0.0, 62.0)]
    [InlineData(DockEdge.Alt, 0.5, 62.0, 0.0, 31.0)]
    [InlineData(DockEdge.Alt, 1.0, 62.0, 0.0, 0.0)]
    [InlineData(DockEdge.Ust, 0.0, 62.0, 0.0, -62.0)]
    [InlineData(DockEdge.Ust, 0.5, 62.0, 0.0, -31.0)]
    [InlineData(DockEdge.Ust, 1.0, 62.0, 0.0, 0.0)]
    [InlineData(DockEdge.Sag, 0.0, 66.0, 66.0, 0.0)]
    [InlineData(DockEdge.Sag, 0.5, 66.0, 33.0, 0.0)]
    [InlineData(DockEdge.Sag, 1.0, 66.0, 0.0, 0.0)]
    [InlineData(DockEdge.Sol, 0.0, 66.0, -66.0, 0.0)]
    [InlineData(DockEdge.Sol, 0.5, 66.0, -33.0, 0.0)]
    [InlineData(DockEdge.Sol, 1.0, 66.0, 0.0, 0.0)]
    public void SlideMath_PlateOffsetDip_MatchesAllEdges(DockEdge edge, double progress, double distance, double expectedDx, double expectedDy)
    {
        var (dx, dy) = SlideMath.PlateOffsetDip(edge, progress, distance);
        Assert.Equal(expectedDx, dx, 10);
        Assert.Equal(expectedDy, dy, 10);
    }

    [Theory]
    [InlineData(DockEdge.Alt)]
    [InlineData(DockEdge.Ust)]
    [InlineData(DockEdge.Sol)]
    [InlineData(DockEdge.Sag)]
    public void SlideMath_MatchesOriginalAnimSlideFormula(DockEdge edge)
    {
        double[] progresses = { -0.05, 0.0, 0.15, 0.5, 0.85, 1.0, 1.04 };
        foreach (double distance in new[] { 14.0, 62.0 })
        {
            foreach (double p in progresses)
            {
                bool side = edge is DockEdge.Sol or DockEdge.Sag;
                double off = distance * (edge is DockEdge.Alt or DockEdge.Sag ? 1 : -1);
                double o = off * (1 - p);
                var (expectedDx, expectedDy) = side ? (o, 0.0) : (0.0, o);

                var (dx, dy) = SlideMath.PlateOffsetDip(edge, p, distance);
                Assert.Equal(expectedDx, dx, 12);
                Assert.Equal(expectedDy, dy, 12);
            }
        }
    }

    [Fact]
    public void VisibleFraction_IsZeroAtOrBeyondSize_AndMonotonicallyDecreases()
    {
        const double w = 600, h = 54;

        Assert.Equal(1.0, SlideMath.VisibleFraction(w, h, 0, 0), 12);
        Assert.Equal(0.0, SlideMath.VisibleFraction(w, h, 0, h), 12);
        Assert.Equal(0.0, SlideMath.VisibleFraction(w, h, 0, -h), 12);
        Assert.Equal(0.0, SlideMath.VisibleFraction(w, h, 0, h + 8), 12);
        Assert.Equal(0.0, SlideMath.VisibleFraction(w, h, w, 0), 12);
        Assert.Equal(0.0, SlideMath.VisibleFraction(w, h, -w, 0), 12);
        Assert.Equal(0.0, SlideMath.VisibleFraction(w, h, -w - 8, 0), 12);

        double prev = 1.0;
        for (int step = 1; step <= 20; step++)
        {
            double dy = h * step / 20.0;
            double frac = SlideMath.VisibleFraction(w, h, 0, dy);
            Assert.True(frac < prev, $"dy={dy}: frac={frac} önceki={prev} değerinden küçük olmalıydı");
            prev = frac;
        }
        Assert.Equal(0.0, prev, 12);
    }

    [Theory]
    [InlineData(DockEdge.Alt, 600, 54)]
    [InlineData(DockEdge.Ust, 600, 54)]
    [InlineData(DockEdge.Sol, 58, 420)]
    [InlineData(DockEdge.Sag, 58, 420)]
    public void VisibleFraction_AutoHideClearsBeforeSpringTailSettles(DockEdge edge, double w, double h)
    {
        bool side = edge is DockEdge.Sol or DockEdge.Sag;
        double size = side ? w : h;
        double dist = size + 8.0; // DockWindow.UpdateVisibility formülü

        double prev = 1.0;
        for (int i = 1; i <= 20; i++)
        {
            double p = 1.0 - i / 20.0; // 0.95 .. 0.0
            var (dx, dy) = SlideMath.PlateOffsetDip(edge, p, dist);
            double frac = SlideMath.VisibleFraction(w, h, dx, dy);
            Assert.True(frac <= prev);
            prev = frac;
        }

        // Yay p=0'a oturmadan önce (ör. p=0.1 → off = 0.9*(size+8) > size) plaka tamamen boş
        var (earlyDx, earlyDy) = SlideMath.PlateOffsetDip(edge, 0.1, dist);
        Assert.Equal(0.0, SlideMath.VisibleFraction(w, h, earlyDx, earlyDy), 12);
    }

    [Fact]
    public void CamMaterial_DarkTransparent_Matches178Spec()
    {
        var s = DockMaterial.For(dark: true, transparencyEnabled: true);

        Assert.True(s.Acrylic);
        Assert.Equal(DockMaterial.ToAbgr(0xC2, 20, 24, 34), s.AcrylicTintAbgr);
        Assert.Equal(new[]
        {
            (0.00, 0x14FFFFFFu),
            (0.45, 0x00FFFFFFu),
            (1.00, 0x140A84FFu),
        }, s.PlateFillStops);
        Assert.Equal(0x66000000u, s.HairlineArgb);
        Assert.Equal(new[]
        {
            (0.00, 0x80FFFFFFu),
            (0.35, 0x2AFFFFFFu),
            (1.00, 0x1AFFFFFFu),
        }, s.RimStops);
        Assert.Equal(0x26000000u, s.TileFillArgb);
        Assert.Equal(0x1FFFFFFFu, s.TileHoverArgb);
        Assert.Equal(0xFFFFFFFFu, s.FgArgb);
        Assert.Equal(0xCCFFFFFFu, s.FgDimArgb);
        Assert.Equal(0x40FFFFFFu, s.TrackArgb);
    }

    [Fact]
    public void CamMaterial_LightTransparent_Matches178Spec()
    {
        var s = DockMaterial.For(dark: false, transparencyEnabled: true);

        Assert.True(s.Acrylic);
        Assert.Equal(DockMaterial.ToAbgr(0xCC, 246, 247, 250), s.AcrylicTintAbgr);
        Assert.Equal(new[]
        {
            (0.00, 0x73FFFFFFu),
            (0.45, 0x00FFFFFFu),
            (1.00, 0x100A84FFu),
        }, s.PlateFillStops);
        Assert.Equal(0x22000000u, s.HairlineArgb);
        Assert.Equal(new[]
        {
            (0.00, 0xE6FFFFFFu),
            (0.35, 0x66FFFFFFu),
            (1.00, 0x40FFFFFFu),
        }, s.RimStops);
        Assert.Equal(0x0F000000u, s.TileFillArgb);
        Assert.Equal(0x1A000000u, s.TileHoverArgb);
        Assert.Equal(0xFF1C1C1Eu, s.FgArgb);
        Assert.Equal(0xCC1C1C1Eu, s.FgDimArgb);
        Assert.Equal(0x24000000u, s.TrackArgb);
    }

    [Theory]
    [InlineData(true, 0xFF1C1E24u)]
    [InlineData(false, 0xFFEEF0F4u)]
    public void CamMaterial_OpaqueFallback_DisablesAcrylicAndPreservesAppearance(bool dark, uint expectedPlate)
    {
        var t = DockMaterial.For(dark, transparencyEnabled: true);
        var o = DockMaterial.For(dark, transparencyEnabled: false);

        Assert.False(o.Acrylic);
        Assert.Equal(0u, o.AcrylicTintAbgr);
        Assert.Equal(expectedPlate, DockMaterial.PopupFillArgb(dark));
        Assert.All(o.PlateFillStops, st => Assert.Equal(expectedPlate, st.Argb));
        Assert.Equal(t.HairlineArgb, o.HairlineArgb);
        Assert.Equal(t.RimStops, o.RimStops);
        Assert.Equal(t.TileFillArgb, o.TileFillArgb);
        Assert.Equal(t.TileHoverArgb, o.TileHoverArgb);
        Assert.Equal(t.FgArgb, o.FgArgb);
        Assert.Equal(t.FgDimArgb, o.FgDimArgb);
        Assert.Equal(t.TrackArgb, o.TrackArgb);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CamMaterial_MeetsWcagContrastOverWorstBackdrop(bool dark)
    {
        var s = DockMaterial.For(dark, transparencyEnabled: true);
        uint bg = DockMaterial.WorstCaseTextBackground(dark);

        double primaryContrast = DockMaterial.Contrast(s.FgArgb, bg);
        uint dimComposited = DockMaterial.Over(s.FgDimArgb, bg);
        double dimContrast = DockMaterial.Contrast(dimComposited, bg);

        Assert.True(primaryContrast >= 7.0, $"dark={dark}: Fg kontrastı {primaryContrast:F2} < 7");
        Assert.True(dimContrast >= 4.5, $"dark={dark}: FgDim kontrastı {dimContrast:F2} < 4.5");

        uint opaqueBg = DockMaterial.Over(s.TileFillArgb, DockMaterial.PopupFillArgb(dark));
        Assert.True(DockMaterial.Contrast(s.FgArgb, opaqueBg) >= 7.0);
        Assert.True(DockMaterial.Contrast(DockMaterial.Over(s.FgDimArgb, opaqueBg), opaqueBg) >= 4.5);
    }

    [Fact]
    public void CamMaterial_RimAndTintAlphaInvariants()
    {
        var dark = DockMaterial.For(dark: true, transparencyEnabled: true);
        var light = DockMaterial.For(dark: false, transparencyEnabled: true);

        Assert.True((dark.AcrylicTintAbgr >> 24) >= 0xB8);
        Assert.True((light.AcrylicTintAbgr >> 24) >= 0xC0);

        Assert.True((dark.RimTopArgb >> 24) > (dark.RimBottomArgb >> 24));
        Assert.True((light.RimTopArgb >> 24) > (light.RimBottomArgb >> 24));
        Assert.True((dark.RimStops[0].Argb >> 24) > (dark.RimStops[1].Argb >> 24));
        Assert.True((dark.RimStops[1].Argb >> 24) > (dark.RimStops[2].Argb >> 24));
        Assert.True((light.RimStops[0].Argb >> 24) > (light.RimStops[1].Argb >> 24));
        Assert.True((light.RimStops[1].Argb >> 24) > (light.RimStops[2].Argb >> 24));
    }

    [Fact]
    public void LuminanceContrastAndOver_HelpersAreExact()
    {
        Assert.Equal(0.0, DockMaterial.RelativeLuminance(0x000000u), 12);
        Assert.Equal(1.0, DockMaterial.RelativeLuminance(0xFFFFFFu), 12);

        Assert.Equal(21.0, DockMaterial.Contrast(0x000000u, 0xFFFFFFu), 9);
        Assert.Equal(21.0, DockMaterial.Contrast(0xFFFFFFFFu, 0xFF000000u), 9);
        Assert.Equal(1.0, DockMaterial.Contrast(0x141822u, 0x141822u), 12);
        Assert.Equal(1.0, DockMaterial.Contrast(0x0A84FFu, 0x0A84FFu), 12);
        Assert.Equal(
            DockMaterial.Contrast(0x0A84FFu, 0x1C1C1Eu),
            DockMaterial.Contrast(0x1C1C1Eu, 0x0A84FFu),
            12);

        Assert.Equal(0xFF123456u, DockMaterial.Over(0xFF123456u, 0xAABBCCu));
        Assert.Equal(0xFFAABBCCu, DockMaterial.Over(0x00123456u, 0xAABBCCu));
    }
}
