using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace KutiDock.Core;

/// <summary>
/// 1.7.4: Apple Liquid Glass malzeme parametreleri (docs/liquid-glass-prototype.py referansından).
/// </summary>
/// <param name="BezelFrac">Mercek kenar genişliğinin plaka yüksekliğine oranı (plaka: 0,42; hap: 0,30).</param>
/// <param name="Strength">Kırılma/büyütme gücü (plaka: 0,55; hap: 0,35).</param>
/// <param name="BlurRadius">100% DPI'deki kutu bulanıklık yarıçapı (iki geçiş uygulanır; plaka: 2, hap: 0).</param>
/// <param name="Chroma">Kenardaki kromatik dağılma oranı (K: 1+chroma, M: 1-chroma; varsayılan: 0,10).</param>
/// <param name="Saturation">Renk doygunluğu çarpanı (plaka: 1,45; hap: 1,0).</param>
/// <param name="Rim">Üst-sol ışık yönüne bakan ince kenar parlaması (plaka: 0,55; hap: 0,42).</param>
/// <param name="RimBack">Ters yöndeki ikincil kenar parlaması (plaka: 0,30; hap: 0,22).</param>
/// <param name="Glow">Yumuşak iç kenar parıltısı (plaka: 0,10; hap: 0,06).</param>
/// <param name="HazeDark">Koyu arka planları hafifçe açan uyarlanabilir sis (plaka: 0,07; hap: 0).</param>
/// <param name="DimBright">Parlak arka planları hafifçe kısan karartma (plaka: 0,22; hap: 0).</param>
public sealed record LiquidGlassParams(
    double BezelFrac,
    double Strength,
    int BlurRadius,
    double Chroma,
    double Saturation,
    double Rim,
    double RimBack,
    double Glow,
    double HazeDark,
    double DimBright)
{
    /// <summary>Ana dock plakası için varsayılan Liquid Glass parametreleri.</summary>
    public static readonly LiquidGlassParams Default = new(
        BezelFrac: 0.42,
        Strength: 0.55,
        BlurRadius: 2,
        Chroma: 0.10,
        Saturation: 1.45,
        Rim: 0.55,
        RimBack: 0.30,
        Glow: 0.10,
        HazeDark: 0.07,
        DimBright: 0.22);

    /// <summary>Plaka sonucunun üzerine çizilen widget hapları için Liquid Glass parametreleri.</summary>
    public static readonly LiquidGlassParams PillParams = new(
        BezelFrac: 0.30,
        Strength: 0.35,
        BlurRadius: 0,
        Chroma: 0.10,
        Saturation: 1.0,
        Rim: 0.42,
        RimBack: 0.22,
        Glow: 0.06,
        HazeDark: 0.0,
        DimBright: 0.0);
}

/// <summary>Plaka koordinatlarında (piksel) bir cam hap dikdörtgeni.</summary>
public readonly record struct GlassRect(int X, int Y, int W, int H, double Radius);

/// <summary>Plaka sınırları içindeki tek bir widget hapının önceden hesaplanmış mercek haritası.</summary>
public sealed class PillLensMap
{
    internal PillLensMap(int x, int y, int w, int h, float[] dx, float[] dy, byte[] specular, byte[] cover)
    {
        X = x; Y = y; Width = w; Height = h;
        Dx = dx; Dy = dy; Specular = specular; Cover = cover;
    }

    public int X { get; }
    public int Y { get; }
    public int Width { get; }
    public int Height { get; }
    internal float[] Dx { get; }
    internal float[] Dy { get; }
    internal byte[] Specular { get; }
    internal byte[] Cover { get; }
}

/// <summary>
/// Plaka ve widget hapları için piksel başına önceden hesaplanmış kırılma kaydırması (dx, dy),
/// kenar parlaması (specular) ve kenar yumuşatma kapsamı (cover).
/// </summary>
public sealed class LensMap
{
    internal LensMap(int w, int h, double radiusPx, float[] dx, float[] dy, byte[] specular, byte[] cover, IReadOnlyList<PillLensMap> pills)
    {
        Width = w;
        Height = h;
        RadiusPx = radiusPx;
        Dx = dx;
        Dy = dy;
        Specular = specular;
        Cover = cover;
        Pills = pills;
    }

    public int Width { get; }
    public int Height { get; }
    public double RadiusPx { get; }
    public float[] Dx { get; }
    public float[] Dy { get; }
    public byte[] Specular { get; }
    public byte[] Cover { get; }
    public IReadOnlyList<PillLensMap> Pills { get; }

    /// <summary>
    /// Verilen plaka boyutu, köşe yarıçapı, parametreler ve isteğe bağlı widget hapları için mercek haritası üretir.
    /// <paramref name="shapeSdf"/> verilmezse <see cref="ContinuousCorner"/> sürekli köşe geometrisi kullanılır.
    /// </summary>
    public static LensMap Build(
        int w, int h, double radiusPx, LiquidGlassParams p,
        IReadOnlyList<GlassRect>? pills = null,
        Func<double, double, double>? shapeSdf = null)
    {
        if (w <= 0 || h <= 0)
            return new LensMap(Math.Max(0, w), Math.Max(0, h), radiusPx, [], [], [], [], []);

        double bezel = Math.Max(1e-6, p.BezelFrac * h);
        var (dx, dy, spec, cover) = BuildGrid(w, h, radiusPx, bezel, p, shapeSdf);

        var pillMaps = new List<PillLensMap>();
        if (pills != null)
        {
            for (int i = 0; i < pills.Count; i++)
            {
                var r = pills[i];
                int x0 = Math.Max(0, r.X);
                int y0 = Math.Max(0, r.Y);
                int x1 = Math.Min(w, r.X + r.W);
                int y1 = Math.Min(h, r.Y + r.H);
                int pw = x1 - x0;
                int ph = y1 - y0;
                if (pw <= 1 || ph <= 1) continue;

                var pp = LiquidGlassParams.PillParams;
                double pillBezel = Math.Max(1e-6, pp.BezelFrac * r.H);
                // Hap kendi tam boyutunda değerlendirilir, plaka içine taşan kısmı kırpılır
                var fullSdf = new ContinuousCornerSdf(r.W, r.H, r.Radius, pillBezel);
                int ox = x0 - r.X;
                int oy = y0 - r.Y;
                var (pdx, pdy, pspec, pcover) = BuildGrid(pw, ph, r.Radius, pillBezel, pp,
                    (lx, ly) => fullSdf.Eval(lx + ox, ly + oy));
                pillMaps.Add(new PillLensMap(x0, y0, pw, ph, pdx, pdy, pspec, pcover));
            }
        }

        return new LensMap(w, h, radiusPx, dx, dy, spec, cover, pillMaps);
    }

    static (float[] dx, float[] dy, byte[] spec, byte[] cover) BuildGrid(
        int w, int h, double radiusPx, double bezel, LiquidGlassParams p,
        Func<double, double, double>? customSdf)
    {
        int len = w * h;
        var dx = new float[len];
        var dy = new float[len];
        var spec = new byte[len];
        var cover = new byte[len];

        ContinuousCornerSdf? ccSdf = customSdf == null ? new ContinuousCornerSdf(w, h, radiusPx, bezel) : null;
        const double eps = 0.5;
        const double lx = -0.6, ly = -0.8;

        for (int y = 0; y < h; y++)
        {
            double py = y + 0.5;
            int row = y * w;
            for (int x = 0; x < w; x++)
            {
                double px = x + 0.5;
                int idx = row + x;

                double d = ccSdf != null ? ccSdf.Eval(px, py) : customSdf!(px, py);
                double cov = Math.Clamp(0.5 - d, 0.0, 1.0);
                if (cov <= 0.0)
                {
                    cover[idx] = 0;
                    continue;
                }
                cover[idx] = (byte)Math.Clamp((int)Math.Round(cov * 255.0), 0, 255);

                double gx = (ccSdf != null ? ccSdf.Eval(px + eps, py) - ccSdf.Eval(px - eps, py) : customSdf!(px + eps, py) - customSdf!(px - eps, py));
                double gy = (ccSdf != null ? ccSdf.Eval(px, py + eps) - ccSdf.Eval(px, py - eps) : customSdf!(px, py + eps) - customSdf!(px, py - eps));
                double n = Math.Sqrt(gx * gx + gy * gy) + 1e-9;
                double nx = gx / n;
                double ny = gy / n;

                double dist = d < 0.0 ? -d : 0.0;
                double xNorm = Math.Clamp(dist / bezel, 0.0, 1.0);
                double oneMinusX = 1.0 - xNorm;
                double oneMinusX4 = oneMinusX * oneMinusX;
                oneMinusX4 *= oneMinusX4;
                double hgt = Math.Pow(1.0 - oneMinusX4, 0.25);
                double disp = p.Strength * bezel * (1.0 - hgt);

                dx[idx] = (float)(-nx * disp);
                dy[idx] = (float)(-ny * disp);

                double dot = nx * lx + ny * ly;
                double facing = dot > 0.0 ? (dot < 1.0 ? dot : 1.0) : 0.0;
                double back = -dot > 0.0 ? (-dot < 1.0 ? -dot : 1.0) : 0.0;
                double crisp = Math.Exp(-dist / 0.9);
                double soft = oneMinusX * oneMinusX * oneMinusX;
                double sp = crisp * (p.Rim * (0.25 + 0.75 * Math.Pow(facing, 1.5)) + p.RimBack * Math.Pow(back, 1.5))
                            + p.Glow * soft * (0.4 + 0.6 * facing);
                spec[idx] = (byte)Math.Clamp((int)Math.Round(Math.Clamp(sp, 0.0, 1.0) * 255.0), 0, 255);
            }
        }

        return (dx, dy, spec, cover);
    }

    /// <summary>
    /// <see cref="ContinuousCorner.RoundedRect"/> geometrisiyle birebir eşleşen işaretli uzaklık alanı (SDF).
    /// Köşe kutularının (radius*1,6 + bezel) dışında düz kenar uzaklığı kullanır; köşe kutularında
    /// sürekli köşe çokgen parçalarına tam uzaklık hesaplar.
    /// </summary>
    sealed class ContinuousCornerSdf
    {
        readonly double _hx, _hy, _e, _cx, _cy, _cornerBox;
        readonly (double X, double Y)[] _corner; // (hx, cy) -> (cx, hy)

        public ContinuousCornerSdf(double w, double h, double r, double bezel)
        {
            _hx = w * 0.5;
            _hy = h * 0.5;
            if (r <= 0.0)
            {
                _e = 0.0;
                _cx = _hx;
                _cy = _hy;
                _cornerBox = 0.0;
                _corner = [];
                return;
            }

            const int perCorner = 12;
            double smoothing = ContinuousCorner.Smoothing;
            double n = 2.0 + 3.0 * smoothing;
            double exp2n = 2.0 / n;
            _e = Math.Min(r * (1.0 + smoothing * 0.88), Math.Min(_hx, _hy));
            _cx = _hx - _e;
            _cy = _hy - _e;
            _cornerBox = Math.Max(_e, r * 1.6) + bezel + 4.0;

            _corner = new (double, double)[perCorner + 1];
            for (int i = 0; i <= perCorner; i++)
            {
                double t = Math.PI / 2.0 * i / perCorner;
                double ddx = _e * Math.Pow(Math.Cos(t), exp2n);
                double ddy = _e * Math.Pow(Math.Sin(t), exp2n);
                _corner[i] = (Math.Min(_cx + ddx, _hx), Math.Min(_cy + ddy, _hy));
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double Eval(double px, double py)
        {
            double sx = Math.Abs(px - _hx);
            double sy = Math.Abs(py - _hy);

            if (_e <= 0.0)
            {
                double qx = sx - _hx;
                double qy = sy - _hy;
                double ox = qx > 0.0 ? qx : 0.0;
                double oy = qy > 0.0 ? qy : 0.0;
                return Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0.0);
            }

            // Köşe kutusunun dışında yalnızca düz kenar uzaklığı yeterli
            if (_hx - sx >= _cornerBox || _hy - sy >= _cornerBox)
            {
                double qx = sx - _hx;
                double qy = sy - _hy;
                double ox = qx > 0.0 ? qx : 0.0;
                double oy = qy > 0.0 ? qy : 0.0;
                return Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0.0);
            }

            // Köşe kutusu içinde: tüm sınır parçalarına (düz kenarlar + köşe çokgeni) minimum uzaklık
            double minSq = double.PositiveInfinity;

            // Üst/alt düz parça: (0, _hy) - (_cx, _hy)
            if (_cx > 0.0)
            {
                double dsq = DistSegSq(sx, sy, 0.0, _hy, _cx, _hy);
                if (dsq < minSq) minSq = dsq;
            }
            // Sağ/sol düz parça: (_hx, 0) - (_hx, _cy)
            if (_cy > 0.0)
            {
                double dsq = DistSegSq(sx, sy, _hx, 0.0, _hx, _cy);
                if (dsq < minSq) minSq = dsq;
            }
            // Köşe çokgeni: _corner[0] (_hx, _cy) -> _corner[^1] (_cx, _hy)
            for (int i = 0; i < _corner.Length - 1; i++)
            {
                var a = _corner[i];
                var b = _corner[i + 1];
                double dsq = DistSegSq(sx, sy, a.X, a.Y, b.X, b.Y);
                if (dsq < minSq) minSq = dsq;
            }

            double dist = Math.Sqrt(minSq);
            return IsInside(sx, sy) ? -dist : dist;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        bool IsInside(double sx, double sy)
        {
            if (sx > _hx || sy > _hy) return false;
            if (sx <= _cx || sy <= _cy) return true;
            // _corner[0].X == _hx'ten _corner[^1].X == _cx'e monoton azalan X
            for (int i = 0; i < _corner.Length - 1; i++)
            {
                var a = _corner[i];
                var b = _corner[i + 1];
                if (sx <= a.X && sx >= b.X)
                {
                    double span = a.X - b.X;
                    double t = span > 1e-12 ? (a.X - sx) / span : 0.0;
                    double yCurve = a.Y + t * (b.Y - a.Y);
                    return sy <= yCurve;
                }
            }
            return false;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static double DistSegSq(double px, double py, double ax, double ay, double bx, double by)
        {
            double abx = bx - ax;
            double aby = by - ay;
            double apx = px - ax;
            double apy = py - ay;
            double abLenSq = abx * abx + aby * aby;
            if (abLenSq <= 1e-18) return apx * apx + apy * apy;
            double t = Math.Clamp((apx * abx + apy * aby) / abLenSq, 0.0, 1.0);
            double dx = px - (ax + t * abx);
            double dy = py - (ay + t * aby);
            return dx * dx + dy * dy;
        }
    }
}

/// <summary>
/// 1.7.4: CPU üzerinde hızlı Apple Liquid Glass işleme boru hattı (kutu bulanıklığı, sağlama toplamı,
/// ortalama parlaklık ve mercek kırılması/dağılma/parlama). WPF bağımlılığı yoktur.
/// </summary>
public static class LiquidGlass
{
    [ThreadStatic]
    static int[]? t_colSum;

    [ThreadStatic]
    static byte[]? t_pillSrc;

    /// <summary>
    /// Ayrılabilir akan toplamlı kutu bulanıklığı: çağrı başına toplam 2 kutu geçişi (yatay + dikey × 2).
    /// <paramref name="scratch"/> boyutu en az <c>w * h * 4</c> olmalıdır.
    /// </summary>
    public static void BoxBlurBgra(Span<byte> img, int w, int h, int radius, byte[] scratch)
    {
        if (radius <= 0 || w <= 0 || h <= 0) return;
        int need = w * h * 4;
        if (img.Length < need) return;
        if (scratch == null || scratch.Length < need) scratch = new byte[need];

        Span<byte> tmp = scratch.AsSpan(0, need);
        int k = 2 * radius + 1;
        int half = k >> 1;

        for (int pass = 0; pass < 2; pass++)
        {
            // Yatay geçiş: img -> tmp
            for (int y = 0; y < h; y++)
            {
                int row = y * w * 4;
                int b0 = img[row];
                int g0 = img[row + 1];
                int r0 = img[row + 2];
                int a0 = img[row + 3];

                int sumB = b0 * (radius + 1);
                int sumG = g0 * (radius + 1);
                int sumR = r0 * (radius + 1);
                int sumA = a0 * (radius + 1);
                for (int i = 1; i <= radius; i++)
                {
                    int xi = Math.Min(i, w - 1) * 4 + row;
                    sumB += img[xi];
                    sumG += img[xi + 1];
                    sumR += img[xi + 2];
                    sumA += img[xi + 3];
                }

                for (int x = 0; x < w; x++)
                {
                    int dst = row + x * 4;
                    tmp[dst] = (byte)((sumB + half) / k);
                    tmp[dst + 1] = (byte)((sumG + half) / k);
                    tmp[dst + 2] = (byte)((sumR + half) / k);
                    tmp[dst + 3] = (byte)((sumA + half) / k);

                    int leave = Math.Max(x - radius, 0) * 4 + row;
                    int enter = Math.Min(x + radius + 1, w - 1) * 4 + row;
                    sumB += img[enter] - img[leave];
                    sumG += img[enter + 1] - img[leave + 1];
                    sumR += img[enter + 2] - img[leave + 2];
                    sumA += img[enter + 3] - img[leave + 3];
                }
            }

            // Dikey geçiş: tmp -> img (satır satır bellek dostu akan toplam)
            int colLen = w * 4;
            int[]? colSum = t_colSum;
            if (colSum == null || colSum.Length < colLen)
                t_colSum = colSum = new int[colLen];

            int stride = w * 4;
            int mul0 = radius + 1;
            for (int i = 0; i < colLen; i++)
                colSum[i] = tmp[i] * mul0;

            for (int ry = 1; ry <= radius; ry++)
            {
                int rOff = Math.Min(ry, h - 1) * stride;
                for (int i = 0; i < colLen; i++)
                    colSum[i] += tmp[rOff + i];
            }

            for (int y = 0; y < h; y++)
            {
                int dstRow = y * stride;
                for (int i = 0; i < colLen; i++)
                    img[dstRow + i] = (byte)((colSum[i] + half) / k);

                int leaveRow = Math.Max(y - radius, 0) * stride;
                int enterRow = Math.Min(y + radius + 1, h - 1) * stride;
                for (int i = 0; i < colLen; i++)
                    colSum[i] += tmp[enterRow + i] - tmp[leaveRow + i];
            }
        }
    }

    /// <summary>BGRA tamponunun ortalama göreli parlaklığını [0..1] aralığında döndürür.</summary>
    public static double MeanLuminance(ReadOnlySpan<byte> bgra, int w, int h, int step = 4)
    {
        if (w <= 0 || h <= 0 || bgra.Length < w * h * 4) return 0.0;
        if (step < 1) step = 1;
        double sum = 0.0;
        int count = 0;
        int stride = w * 4;
        for (int y = 0; y < h; y += step)
        {
            int row = y * stride;
            for (int x = 0; x < w; x += step)
            {
                int i = row + x * 4;
                sum += 0.0722 * bgra[i] + 0.7152 * bgra[i + 1] + 0.2126 * bgra[i + 2];
                count++;
            }
        }
        return count > 0 ? (sum / (count * 255.0)) : 0.0;
    }

    /// <summary>Değişiklik algılama için örneklenmiş pikseller üzerinden hızlı FNV-1a sağlama toplamı.</summary>
    public static ulong Checksum(ReadOnlySpan<byte> bgra, int step = 7)
    {
        if (step < 1) step = 1;
        ulong hash = 14695981039346656037UL;
        int stride = step * 4;
        for (int i = 0; i + 2 < bgra.Length; i += stride)
        {
            hash ^= bgra[i];
            hash *= 1099511628211UL;
            hash ^= bgra[i + 1];
            hash *= 1099511628211UL;
            hash ^= bgra[i + 2];
            hash *= 1099511628211UL;
        }
        return hash;
    }

    /// <summary>
    /// Bulanıklaştırılmış ekran yakalamasından Liquid Glass plakasını ve ardından plaka sonucu üzerinden
    /// widget hap merceklerini <paramref name="dstPbgra"/> (premultiplied Pbgra32) hedefine işler.
    /// </summary>
    public static void Render(
        ReadOnlySpan<byte> srcBgra, int srcW, int srcH, int ox, int oy,
        LensMap map, LiquidGlassParams p, double meanLum, Span<byte> dstPbgra)
    {
        int w = map.Width;
        int h = map.Height;
        if (w <= 0 || h <= 0 || srcW <= 0 || srcH <= 0) return;
        if (srcBgra.Length < srcW * srcH * 4 || dstPbgra.Length < w * h * 4) return;

        float sat = (float)p.Saturation;
        float chroma = (float)p.Chroma;
        float cPlus = 1f + chroma;
        float cMinus = 1f - chroma;

        double m = Math.Clamp(meanLum, 0.0, 1.0);
        double haze = p.HazeDark * (1.0 - m);
        double dim = p.DimBright * Math.Max(0.0, (m - 0.45) / 0.55);
        float scale = (float)((1.0 - haze) * (1.0 - dim));
        float offset255 = (float)(haze * (1.0 - dim) * 255.0);

        float maxX = srcW > 1 ? srcW - 1.001f : 0f;
        float maxY = srcH > 1 ? srcH - 1.001f : 0f;

        float[] mapDx = map.Dx;
        float[] mapDy = map.Dy;
        byte[] mapSpec = map.Specular;
        byte[] mapCover = map.Cover;
        int srcStride = srcW * 4;

        for (int y = 0; y < h; y++)
        {
            int row = y * w;
            int syBase = oy + y;
            for (int x = 0; x < w; x++)
            {
                int idx = row + x;
                int dst = idx * 4;
                byte cov = mapCover[idx];
                if (cov == 0)
                {
                    dstPbgra[dst] = 0;
                    dstPbgra[dst + 1] = 0;
                    dstPbgra[dst + 2] = 0;
                    dstPbgra[dst + 3] = 0;
                    continue;
                }

                float dx = mapDx[idx];
                float dy = mapDy[idx];
                float sxBase = ox + x;

                float b, g, r;
                if (dx == 0f && dy == 0f)
                {
                    int ix = Math.Clamp((int)sxBase, 0, srcW - 1);
                    int iy = Math.Clamp(syBase, 0, srcH - 1);
                    int si = iy * srcStride + ix * 4;
                    b = srcBgra[si];
                    g = srcBgra[si + 1];
                    r = srcBgra[si + 2];
                }
                else
                {
                    b = SampleChannel(srcBgra, srcW, srcH, srcStride, maxX, maxY, sxBase + dx * cMinus, syBase + dy * cMinus, 0);
                    g = SampleChannel(srcBgra, srcW, srcH, srcStride, maxX, maxY, sxBase + dx, syBase + dy, 1);
                    r = SampleChannel(srcBgra, srcW, srcH, srcStride, maxX, maxY, sxBase + dx * cPlus, syBase + dy * cPlus, 2);
                }

                // Doygunluk artışı
                if (sat != 1f)
                {
                    float lum = 0.0722f * b + 0.7152f * g + 0.2126f * r;
                    b = Math.Clamp(lum + (b - lum) * sat, 0f, 255f);
                    g = Math.Clamp(lum + (g - lum) * sat, 0f, 255f);
                    r = Math.Clamp(lum + (r - lum) * sat, 0f, 255f);
                }

                // Uyarlanabilir sis ve parlak arka plan karartması
                b = b * scale + offset255;
                g = g * scale + offset255;
                r = r * scale + offset255;

                // Kenar parlaması (additive white: out += (1 - out) * spec)
                byte spByte = mapSpec[idx];
                if (spByte != 0)
                {
                    float sp = spByte * (1f / 255f);
                    b += (255f - b) * sp;
                    g += (255f - g) * sp;
                    r += (255f - r) * sp;
                }

                if (cov == 255)
                {
                    dstPbgra[dst] = ClampByte(b);
                    dstPbgra[dst + 1] = ClampByte(g);
                    dstPbgra[dst + 2] = ClampByte(r);
                    dstPbgra[dst + 3] = 255;
                }
                else
                {
                    float a = cov * (1f / 255f);
                    dstPbgra[dst] = (byte)Math.Clamp((int)(b * a + 0.5f), 0, cov);
                    dstPbgra[dst + 1] = (byte)Math.Clamp((int)(g * a + 0.5f), 0, cov);
                    dstPbgra[dst + 2] = (byte)Math.Clamp((int)(r * a + 0.5f), 0, cov);
                    dstPbgra[dst + 3] = cov;
                }
            }
        }

        // Widget hap mercekleri: yakalamadan değil plaka sonucunun üzerinden örneklenir
        var pills = map.Pills;
        if (pills.Count == 0) return;

        var pp = LiquidGlassParams.PillParams;
        float pChroma = (float)pp.Chroma;
        float pPlus = 1f + pChroma;
        float pMinus = 1f - pChroma;
        int plateStride = w * 4;

        for (int pi = 0; pi < pills.Count; pi++)
        {
            var pill = pills[pi];
            int pw = pill.Width;
            int ph = pill.Height;
            if (pw <= 0 || ph <= 0) continue;

            int need = pw * ph * 4;
            byte[]? pSrc = t_pillSrc;
            if (pSrc == null || pSrc.Length < need)
                t_pillSrc = pSrc = new byte[need];

            // Hap dikdörtgenini plaka sonuç tamponundan kopyala (kendi çıktısını okumasın; kısmi alfa varsa düzelt)
            int pStride = pw * 4;
            for (int ly = 0; ly < ph; ly++)
            {
                int srcRow = (pill.Y + ly) * plateStride + pill.X * 4;
                int dstRow = ly * pStride;
                dstPbgra.Slice(srcRow, pStride).CopyTo(pSrc.AsSpan(dstRow, pStride));
                for (int lx = 0; lx < pw; lx++)
                {
                    int si = dstRow + lx * 4;
                    byte a = pSrc[si + 3];
                    if (a > 0 && a < 255)
                    {
                        float invA = 255f / a;
                        pSrc[si] = ClampByte(pSrc[si] * invA);
                        pSrc[si + 1] = ClampByte(pSrc[si + 1] * invA);
                        pSrc[si + 2] = ClampByte(pSrc[si + 2] * invA);
                    }
                }
            }

            float pMaxX = pw > 1 ? pw - 1.001f : 0f;
            float pMaxY = ph > 1 ? ph - 1.001f : 0f;
            float[] pdx = pill.Dx;
            float[] pdy = pill.Dy;
            byte[] pspec = pill.Specular;
            byte[] pcover = pill.Cover;

            for (int ly = 0; ly < ph; ly++)
            {
                int lRow = ly * pw;
                int gRow = (pill.Y + ly) * plateStride + pill.X * 4;
                for (int lx = 0; lx < pw; lx++)
                {
                    int lIdx = lRow + lx;
                    byte pc = pcover[lIdx];
                    if (pc == 0) continue;

                    int gDst = gRow + lx * 4;
                    byte plateA = dstPbgra[gDst + 3];
                    if (plateA == 0) continue;

                    float dx = pdx[lIdx];
                    float dy = pdy[lIdx];
                    float b, g, r;
                    if (dx == 0f && dy == 0f)
                    {
                        int si = lIdx * 4;
                        b = pSrc[si];
                        g = pSrc[si + 1];
                        r = pSrc[si + 2];
                    }
                    else
                    {
                        b = SampleChannel(pSrc, pw, ph, pStride, pMaxX, pMaxY, lx + dx * pMinus, ly + dy * pMinus, 0);
                        g = SampleChannel(pSrc, pw, ph, pStride, pMaxX, pMaxY, lx + dx, ly + dy, 1);
                        r = SampleChannel(pSrc, pw, ph, pStride, pMaxX, pMaxY, lx + dx * pPlus, ly + dy * pPlus, 2);
                    }

                    byte spByte = pspec[lIdx];
                    if (spByte != 0)
                    {
                        float sp = spByte * (1f / 255f);
                        b += (255f - b) * sp;
                        g += (255f - g) * sp;
                        r += (255f - r) * sp;
                    }

                    if (plateA < 255)
                    {
                        float pa = plateA * (1f / 255f);
                        b *= pa; g *= pa; r *= pa;
                    }

                    if (pc == 255)
                    {
                        dstPbgra[gDst] = ClampByte(b, plateA);
                        dstPbgra[gDst + 1] = ClampByte(g, plateA);
                        dstPbgra[gDst + 2] = ClampByte(r, plateA);
                    }
                    else
                    {
                        float ca = pc * (1f / 255f);
                        float inv = 1f - ca;
                        dstPbgra[gDst] = ClampByte(dstPbgra[gDst] * inv + b * ca, plateA);
                        dstPbgra[gDst + 1] = ClampByte(dstPbgra[gDst + 1] * inv + g * ca, plateA);
                        dstPbgra[gDst + 2] = ClampByte(dstPbgra[gDst + 2] * inv + r * ca, plateA);
                    }
                }
            }
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static float SampleChannel(ReadOnlySpan<byte> buf, int w, int h, int stride, float maxX, float maxY, float sx, float sy, int ch)
    {
        if (sx < 0f) sx = 0f; else if (sx > maxX) sx = maxX;
        if (sy < 0f) sy = 0f; else if (sy > maxY) sy = maxY;

        int x0 = (int)sx;
        int y0 = (int)sy;
        float fx = sx - x0;
        float fy = sy - y0;
        int x1 = x0 + 1 < w ? x0 + 1 : x0;
        int y1 = y0 + 1 < h ? y0 + 1 : y0;

        int row0 = y0 * stride;
        int row1 = y1 * stride;
        float a = buf[row0 + x0 * 4 + ch];
        float b = buf[row0 + x1 * 4 + ch];
        float c = buf[row1 + x0 * 4 + ch];
        float d = buf[row1 + x1 * 4 + ch];

        float top = a + (b - a) * fx;
        float bot = c + (d - c) * fx;
        return top + (bot - top) * fy;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    static byte ClampByte(float v, byte max = 255)
    {
        int iv = (int)(v + 0.5f);
        if (iv < 0) return 0;
        return iv > max ? max : (byte)iv;
    }

    /// <summary>
    /// Kayıt defterindeki SystemUsesLightTheme değerinden koyu tema kararını çıkarır (yalnızca int 1 ise açık).
    /// </summary>
    public static bool DarkFromRegistryValue(object? systemUsesLightTheme) =>
        systemUsesLightTheme is not int v || v != 1;
}

/// <summary>
/// Liquid Glass arka plan yakalama döngüsünün uyku sürelerini belirler.
/// </summary>
public static class CaptureSchedule
{
    /// <summary>
    /// Bir sonraki yakalamaya kadarki bekleme süresi (ms): gizliyken -1 (dur),
    /// kayarken/taşınırken 33, son 2 sn içinde değişim olduysa 66, durağanken 250.
    /// </summary>
    public static int NextDelayMs(bool visible, bool moving, double secondsSinceChange)
    {
        if (!visible) return -1;
        if (moving) return 33;
        if (secondsSinceChange < 2.0) return 66;
        return 250;
    }
}
