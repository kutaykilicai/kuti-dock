using System.Windows;
using System.Windows.Media;
using KutiDock.Core;

namespace KutiDock
{
    /// <summary>Dock stilleri. "Cam" yerel akrilik + tek ton + kenar parlaması kullanır, diğerleri düz renk.</summary>
    internal sealed class Theme
    {
        public Brush DockBg, SlideDockBg, DockBorder, PlateRim, TileBg, TileHover, TileBorder, Fg, FgDim, Track;
        public Color RimTop, RimBottom;
        public bool Blur, Glass, Dark = true, Transparency = true;
        public int AccentColor;
        public static readonly Brush Accent = B("#0A84FF"), Red = B("#FF453A"), Green = B("#30D158"), Orange = B("#FF9F0A"), White = B("#FFFFFF");
        public static readonly FontFamily Font = new("Segoe UI Variable Display, Segoe UI Variable Text, Segoe UI");

        public static Theme For(DockStyle s) => s switch
        {
            DockStyle.Siyah => DarkTheme("#F00C0C0E", "#22FFFFFF", false),
            DockStyle.Gece => DarkTheme("#EE0B1222", "#262E4A7A", false, tile: "#33182544", hover: "#4D22345E"),
            DockStyle.Beyaz => new Theme
            {
                DockBg = B("#F2F4F4F6"), DockBorder = B("#14000000"), TileBg = B("#0D000000"), TileHover = B("#1A000000"),
                TileBorder = B("#0F000000"), Fg = B("#FF1C1C1E"), FgDim = B("#991C1C1E"), Track = B("#1F000000"), Blur = false, Dark = false,
            },
            _ => Cam(),
        };

        static Theme Cam()
        {
            bool dark = Native.SystemDark();
            bool transparency = Native.SystemTransparencyEnabled();
            var spec = DockMaterial.For(dark, transparency);
            var dockBg = VGrad(spec.PlateFillStops, ensureHitTest: true);
            var slideBg = spec.Acrylic ? VGrad(DockMaterial.SlidePlateFillStops(spec), ensureHitTest: true) : dockBg;
            Color rimTop = FromArgb(spec.RimTopArgb), rimBottom = FromArgb(spec.RimBottomArgb);
            return new Theme
            {
                Blur = spec.Acrylic,
                Glass = true,
                Dark = dark,
                Transparency = transparency,
                AccentColor = unchecked((int)spec.AcrylicTintAbgr),
                DockBg = dockBg,
                SlideDockBg = slideBg,
                DockBorder = ArgbBrush(spec.HairlineArgb),
                RimTop = rimTop,
                RimBottom = rimBottom,
                PlateRim = VGrad(spec.RimStops),
                TileBg = ArgbBrush(spec.TileFillArgb),
                TileBorder = null,
                TileHover = ArgbBrush(spec.TileHoverArgb),
                Fg = ArgbBrush(spec.FgArgb),
                FgDim = ArgbBrush(spec.FgDimArgb),
                Track = ArgbBrush(spec.TrackArgb),
            };
        }

        static Theme DarkTheme(string bg, string border, bool blur, string tile = "#2E000000", string hover = "#1AFFFFFF") => new()
        {
            DockBg = B(bg), DockBorder = B(border), TileBg = B(tile), TileHover = B(hover), TileBorder = B("#1FFFFFFF"),
            Fg = B("#FFF5F5F7"), FgDim = B("#99F5F5F7"), Track = B("#33FFFFFF"), Blur = blur,
        };

        static Color FromArgb(uint argb) => Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);

        public static SolidColorBrush ArgbBrush(uint argb)
        {
            var b = new SolidColorBrush(FromArgb(argb));
            b.Freeze();
            return b;
        }

        static LinearGradientBrush VGrad((double Offset, uint Argb)[] stops, bool ensureHitTest = false)
        {
            bool anyAlpha = !ensureHitTest;
            if (ensureHitTest)
                foreach (var s in stops)
                    if ((s.Argb >> 24) > 0) { anyAlpha = true; break; }
            var col = new GradientStopCollection(stops.Length);
            foreach (var (offset, argb) in stops)
                col.Add(new GradientStop(FromArgb(anyAlpha ? argb : 0x01000000u), offset));
            var br = new LinearGradientBrush(col, new Point(0, 0), new Point(0, 1));
            br.Freeze();
            return br;
        }

        public static SolidColorBrush B(string hex)
        {
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            b.Freeze();
            return b;
        }
    }
}
