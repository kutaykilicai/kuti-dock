using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using KutiDock.Core;

namespace KutiDock
{
    /// <summary>Dock stilleri. "Cam" akrilik cam malzeme ve sistem bulanıklığı kullanır, diğerleri düz renk.</summary>
    internal sealed class Theme
    {
        public Brush DockBg, DockBorder, TileBg, TileHover, TileBorder, Fg, FgDim, Track;
        public Brush PlateHighlight, PlateShade, Grain, TileHighlight;
        public bool Blur, Glass, Dark = true;
        public int AccentColor;
        public static readonly Brush Accent = B("#0A84FF"), Red = B("#FF453A"), Green = B("#30D158"), Orange = B("#FF9F0A"), White = B("#FFFFFF");
        public static readonly FontFamily Font = new("Segoe UI Variable Display, Segoe UI Variable Text, Segoe UI");

        static readonly Lazy<Brush> CamGrain = new(() =>
        {
            int size = GlassMaterial.GrainSize;
            byte[] pixels = GlassMaterial.Grain(size, GlassMaterial.GrainSeed);
            var bmp = BitmapSource.Create(size, size, 96, 96, PixelFormats.Gray8, null, pixels, size);
            bmp.Freeze();
            var brush = new ImageBrush(bmp)
            {
                TileMode = TileMode.Tile,
                ViewportUnits = BrushMappingMode.Absolute,
                Viewport = new Rect(0, 0, size, size),
                Opacity = GlassMaterial.GrainOpacity,
            };
            brush.Freeze();
            return brush;
        });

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
            var spec = GlassMaterial.For(dark);
            return new Theme
            {
                Blur = true,
                Glass = true,
                Dark = dark,
                AccentColor = GlassMaterial.AccentGradientColor(spec.Tint),
                DockBg = VGrad(255, 255, 255, spec.SpecularTop, 0, spec.SpecularBottom, 1),
                DockBorder = Frozen(Color.FromArgb(Alpha(spec.Hairline), 0, 0, 0)),
                PlateHighlight = VGrad(255, 255, 255, spec.Highlight, 0, 0, spec.HighlightEnd),
                PlateShade = VGrad(0, 0, 0, 0, spec.ShadeStart, spec.Shade, 1),
                Grain = CamGrain.Value,
                TileBg = VGrad(255, 255, 255, spec.TileTop, 0, spec.TileBottom, 1),
                TileHover = VGrad(255, 255, 255, spec.TileTop + spec.TileHoverBoost, 0, spec.TileBottom + spec.TileHoverBoost, 1),
                TileBorder = VGrad(255, 255, 255, spec.TileBorderTop, 0, spec.TileBorderBottom, 1),
                TileHighlight = null,
                Fg = B(dark ? "#FFF5F5F7" : "#FF1C1C1E"),
                FgDim = B(dark ? "#99F5F5F7" : "#991C1C1E"),
                Track = B(dark ? "#33FFFFFF" : "#1F000000"),
            };
        }

        static Theme DarkTheme(string bg, string border, bool blur, string tile = "#2E000000", string hover = "#1AFFFFFF") => new()
        {
            DockBg = B(bg), DockBorder = B(border), TileBg = B(tile), TileHover = B(hover), TileBorder = B("#1FFFFFFF"),
            Fg = B("#FFF5F5F7"), FgDim = B("#99F5F5F7"), Track = B("#33FFFFFF"), Blur = blur,
        };

        static byte Alpha(double a) => (byte)Math.Clamp((int)Math.Round(a * 255.0), 0, 255);

        static SolidColorBrush Frozen(Color c)
        {
            var b = new SolidColorBrush(c);
            b.Freeze();
            return b;
        }

        static LinearGradientBrush VGrad(byte r, byte g, byte b, double a0, double off0, double a1, double off1)
        {
            var br = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new(Color.FromArgb(Alpha(a0), r, g, b), off0),
                    new(Color.FromArgb(Alpha(a1), r, g, b), off1),
                },
                new Point(0, 0), new Point(0, 1));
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
