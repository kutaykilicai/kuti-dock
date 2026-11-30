using KutiDock.Core;
using Xunit;

/// <summary>
/// 1.7.1: sürekli köşeler (squircle), macOS komşu yayılması (DockSpread) ve otomatik gizleme saydamlığı testleri.
/// </summary>
public class V171Tests
{
    [Theory]
    [InlineData(400, 54, 16, ContinuousCorner.Smoothing)]
    [InlineData(58, 400, 16, ContinuousCorner.Smoothing)]
    [InlineData(120, 40, 10, 0.0)]
    [InlineData(100, 40, 500, ContinuousCorner.Smoothing)] // dev yarıçap min(w/2, h/2) ile sınırlanır
    public void ContinuousCorner_BoundsAndSymmetry(double w, double h, double r, double smoothing)
    {
        var pts = ContinuousCorner.RoundedRect(w, h, r, smoothing);
        Assert.True(pts.Count > 4);

        foreach (var (x, y) in pts)
        {
            Assert.InRange(x, 0, w);
            Assert.InRange(y, 0, h);
            Assert.Contains(pts, q => Math.Abs(q.X - (w - x)) < 1e-9 && Math.Abs(q.Y - y) < 1e-9);
            Assert.Contains(pts, q => Math.Abs(q.X - x) < 1e-9 && Math.Abs(q.Y - (h - y)) < 1e-9);
        }
    }

    [Fact]
    public void ContinuousCorner_ZeroSmoothingApproximatesCircle()
    {
        double w = 200, h = 60, r = 16;
        int perCorner = 12;
        var pts = ContinuousCorner.RoundedRect(w, h, r, smoothing: 0, perCorner: perCorner);

        // Sağ-üst köşenin 45° orta noktası (indeks perCorner/2): daire merkezi (w - r, r)'den uzaklık ≈ r
        var mid = pts[perCorner / 2];
        double dx = mid.X - (w - r), dy = mid.Y - r;
        double dist = Math.Sqrt(dx * dx + dy * dy);
        Assert.InRange(Math.Abs(dist - r), 0, 0.5);
    }

    [Fact]
    public void ContinuousCorner_AppleSmoothingStartsBeyond14R()
    {
        double w = 200, h = 60, r = 16;
        var pts = ContinuousCorner.RoundedRect(w, h, r, ContinuousCorner.Smoothing);

        // İlk nokta üst kenarda eğrinin başladığı yerdir; köşeden > 1.4 r geriden başlar (~1.53 r)
        Assert.Equal(0, pts[0].Y, 9);
        Assert.True(w - pts[0].X > 1.4 * r);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-4)]
    public void ContinuousCorner_NonPositiveRadiusReturns4Corners(double r)
    {
        var pts = ContinuousCorner.RoundedRect(120, 50, r);
        Assert.Equal(4, pts.Count);
        Assert.Equal((0, 0), pts[0]);
        Assert.Equal((120, 0), pts[1]);
        Assert.Equal((120, 50), pts[2]);
        Assert.Equal((0, 50), pts[3]);
    }

    [Fact]
    public void ContinuousCorner_HugeRadiusIsClamped()
    {
        double w = 100, h = 40;
        var pts = ContinuousCorner.RoundedRect(w, h, 999);
        Assert.All(pts, p =>
        {
            Assert.InRange(p.X, 0, w);
            Assert.InRange(p.Y, 0, h);
        });
        // e en fazla h/2 = 20 olabilir; ilk nokta en az x >= w - h/2 = 80 olur
        Assert.True(pts[0].X >= w - h / 2.0 - 1e-9);
    }

    [Fact]
    public void DockSpread_AllOnesGiveZeros()
    {
        var offs = DockSpread.Offsets(new[] { 1.0, 1.0, 1.0, 1.0, 1.0 }, Magnify.ClassicPitch, DockSpread.Classic);
        Assert.All(offs, o => Assert.Equal(0.0, o, 12));
        Assert.Equal(0.0, DockSpread.MaxAbs(offs), 12);
    }

    [Fact]
    public void DockSpread_SymmetricScalesGiveAntisymmetricOffsets()
    {
        var scales = new[] { 1.0, 1.2, 1.55, 1.2, 1.0 };
        var offs = DockSpread.Offsets(scales, 42, DockSpread.Classic);
        Assert.Equal(0.0, offs[2], 12);
        for (int i = 0; i < scales.Length; i++)
            Assert.Equal(-offs[scales.Length - 1 - i], offs[i], 12);
    }

    [Fact]
    public void DockSpread_FactorOneMatchesNeighbourGap()
    {
        var scales = new[] { 1.0, 1.18, 1.57, 1.32, 1.05 };
        double pitch = 42;
        var offs = DockSpread.Offsets(scales, pitch, factor: 1.0);
        for (int i = 0; i < scales.Length - 1; i++)
        {
            double gap = pitch + offs[i + 1] - offs[i];
            double expected = pitch * (scales[i] + scales[i + 1]) / 2.0;
            Assert.Equal(expected, gap, 10);
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(4.5)]
    public void DockSpread_ClassicValuesNeverOverlap(double cursorSlot)
    {
        const int count = 9;
        double icon = Magnify.ClassicIcon, max = Magnify.ClassicMax, pitch = Magnify.ClassicPitch;
        var scales = new double[count];
        for (int i = 0; i < count; i++)
            scales[i] = Magnify.Scale((i - cursorSlot) * pitch, icon, max, 1);

        var offs = DockSpread.Offsets(scales, pitch, DockSpread.Classic);
        for (int i = 0; i < count - 1; i++)
        {
            double centerDist = pitch + offs[i + 1] - offs[i];
            double minNoOverlap = icon * (scales[i] + scales[i + 1]) / 2.0;
            Assert.True(centerDist >= minNoOverlap, $"Simge {i} ve {i + 1} çakıştı: mesafe={centerDist:F2}, gereken={minNoOverlap:F2}");
        }
    }

    [Theory]
    [InlineData(-0.2, true, 0.0)]
    [InlineData(0.0, true, 0.0)]
    [InlineData(0.125, true, 0.5)]
    [InlineData(0.25, true, 1.0)]
    [InlineData(0.6, true, 1.0)]
    [InlineData(1.0, true, 1.0)]
    [InlineData(1.5, true, 1.0)]
    [InlineData(-0.1, false, 0.0)]
    [InlineData(0.0, false, 0.0)]
    [InlineData(0.25, false, 0.25)]
    [InlineData(0.7, false, 0.7)]
    [InlineData(1.0, false, 1.0)]
    public void SlideOpacity_MatchesFullAndShortSlides(double progress, bool fullSlide, double expected) =>
        Assert.Equal(expected, AppleMotion.SlideOpacity(progress, fullSlide), 9);
}
