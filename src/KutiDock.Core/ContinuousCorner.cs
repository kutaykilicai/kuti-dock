namespace KutiDock.Core;

/// <summary>
/// Apple tarzı sürekli köşe (squircle): köşe eğrisi bir daire yayı gibi başlamaz, çok daha erken kıvrılmaya
/// başlar ve köşeye hiç teğet kırığı olmadan girer. Parametrik süperellips ile örneklenir.
/// </summary>
public static class ContinuousCorner
{
    /// <summary>
    /// Apple köşe yumuşatma sabiti: 0 → tam daire yayı (r kadar genişlik), 1 → çok erken başlar.
    /// 0,6 değeri Apple'ın "continuous corner"ına karşılık gelir; eğri köşeden ~1,53 r kadar önce başlar.
    /// </summary>
    public const double Smoothing = 0.6;

    /// <summary>
    /// w × h dikdörtgen için sürekli köşeli kapalı çokgen noktaları (saat yönünde, üst kenardan başlar).
    /// r ≤ 0 → 4 köşe noktası (sade dikdörtgen). Tüm noktalar [0,w]×[0,h] içinde kalır, simetrik.
    /// <para>
    /// Köşe başına <paramref name="perCorner"/> nokta; köşe genişliği e = min(r*(1+smoothing*0.88), w/2, h/2).
    /// Süperellips üssü n = 2+3*smoothing (smoothing=0 → n=2 = tam daire, 0.6 → n=3.8).
    /// Parametrik: dx = e*|cos t|^(2/n)*sign(cos t), dy = e*|sin t|^(2/n)*sign(sin t), t=[0,π/2].
    /// </para>
    /// </summary>
    public static System.Collections.Generic.List<(double X, double Y)> RoundedRect(
        double w, double h, double r,
        double smoothing = Smoothing,
        int perCorner = 12)
    {
        var pts = new System.Collections.Generic.List<(double X, double Y)>();
        if (w <= 0 || h <= 0) return pts;
        smoothing = Math.Max(0, smoothing);
        perCorner = Math.Max(1, perCorner);

        // r ≤ 0: düz dikdörtgen, 4 köşe noktası
        if (r <= 0)
        {
            pts.Add((0, 0));
            pts.Add((w, 0));
            pts.Add((w, h));
            pts.Add((0, h));
            return pts;
        }

        // Süperellips üssü: smoothing 0 → n=2 (tam daire), smoothing 0.6 → n=3.8
        double n = 2 + 3 * smoothing;
        double exp2n = 2.0 / n; // parametrik: |cos t|^(2/n)

        // Eğrinin başladığı mesafe (köşeden e kadar önce başlar)
        double e = Math.Min(r * (1 + smoothing * 0.88), Math.Min(w / 2.0, h / 2.0));

        // Parametrik süperellips birimi: t [0, π/2] arasında, cos ve sin pozitif
        // dx(t) = e * cos(t)^(2/n), dy(t) = e * sin(t)^(2/n)
        // t=0: dx=e, dy=0 (kenarla kesişme)
        // t=π/2: dx=0, dy=e (köşeye en yakın, diğer kenarla kesişme)

        // Saat yönünde 4 köşe üretimi:
        // 1. Sağ-üst köşe: merkez (w-e, e); üst kenarda x=w-e..w, y=0;  sağ kenarda x=w, y=0..e
        //    t=π/2→0: x=(w-e)+dx(π/2→0)=w-e..w, y=e-dy(π/2→0)=0..e → ters sıra
        // 2. Sağ-alt köşe: merkez (w-e, h-e); sağ kenarda x=w, y=h-e..h; alt kenarda x=w-e..w, y=h
        //    t=0→π/2: x=(w-e)+dx, y=(h-e)+dy
        // 3. Sol-alt köşe: merkez (e, h-e); alt kenarda x=e..0, y=h; sol kenarda x=0, y=h-e..h
        //    t=π/2→0: x=e-dx(π/2→0), y=(h-e)+dy(π/2→0) → ters sıra
        // 4. Sol-üst köşe: merkez (e, e); sol kenarda x=0, y=e..0; üst kenarda x=0..e, y=0
        //    t=0→π/2: x=e-dx, y=e-dy

        // Sağ-üst köşe (ters: t=π/2'den 0'a; üst kenara bağlanmak için)
        for (int i = perCorner; i >= 0; i--)
        {
            double t = Math.PI / 2.0 * i / perCorner;
            double dx = e * Math.Pow(Math.Cos(t), exp2n);
            double dy = e * Math.Pow(Math.Sin(t), exp2n);
            pts.Add((Math.Clamp((w - e) + dx, 0, w), Math.Clamp(e - dy, 0, h)));
        }

        // Sağ-alt köşe (normal: t=0'dan π/2'ye)
        for (int i = 0; i <= perCorner; i++)
        {
            double t = Math.PI / 2.0 * i / perCorner;
            double dx = e * Math.Pow(Math.Cos(t), exp2n);
            double dy = e * Math.Pow(Math.Sin(t), exp2n);
            pts.Add((Math.Clamp((w - e) + dx, 0, w), Math.Clamp((h - e) + dy, 0, h)));
        }

        // Sol-alt köşe (ters: t=π/2'den 0'a; alt kenara bağlanmak için)
        for (int i = perCorner; i >= 0; i--)
        {
            double t = Math.PI / 2.0 * i / perCorner;
            double dx = e * Math.Pow(Math.Cos(t), exp2n);
            double dy = e * Math.Pow(Math.Sin(t), exp2n);
            pts.Add((Math.Clamp(e - dx, 0, w), Math.Clamp((h - e) + dy, 0, h)));
        }

        // Sol-üst köşe (normal: t=0'dan π/2'ye)
        for (int i = 0; i <= perCorner; i++)
        {
            double t = Math.PI / 2.0 * i / perCorner;
            double dx = e * Math.Pow(Math.Cos(t), exp2n);
            double dy = e * Math.Pow(Math.Sin(t), exp2n);
            pts.Add((Math.Clamp(e - dx, 0, w), Math.Clamp(e - dy, 0, h)));
        }

        return pts;
    }
}
