using System.Windows;
using System.Windows.Media;
using KutiDock.Core;

namespace KutiDock;

internal sealed class Theme
{
	public Brush DockBg;

	public Brush SlideDockBg;

	public Brush DockBorder;

	public Brush PlateRim;

	public Brush TileBg;

	public Brush TileHover;

	public Brush TileBorder;

	public Brush Fg;

	public Brush FgDim;

	public Brush Track;

	public Color RimTop;

	public Color RimBottom;

	public bool Blur;

	public bool Glass;

	public bool Dark = true;

	public bool Transparency = true;

	public int AccentColor;

	public static readonly Brush Accent = B("#0A84FF");

	public static readonly Brush Red = B("#FF453A");

	public static readonly Brush Green = B("#30D158");

	public static readonly Brush Orange = B("#FF9F0A");

	public static readonly Brush White = B("#FFFFFF");

	public static readonly FontFamily Font = new FontFamily("Segoe UI Variable Display, Segoe UI Variable Text, Segoe UI");

	public static Theme For(DockStyle s)
	{
		return s switch
		{
			DockStyle.Siyah => DarkTheme("#F00C0C0E", "#22FFFFFF", blur: false), 
			DockStyle.Gece => DarkTheme("#EE0B1222", "#262E4A7A", blur: false, "#33182544", "#4D22345E"), 
			DockStyle.Beyaz => new Theme
			{
				DockBg = B("#F2F4F4F6"),
				DockBorder = B("#14000000"),
				TileBg = B("#0D000000"),
				TileHover = B("#1A000000"),
				TileBorder = B("#0F000000"),
				Fg = B("#FF1C1C1E"),
				FgDim = B("#991C1C1E"),
				Track = B("#1F000000"),
				Blur = false,
				Dark = false
			}, 
			_ => Cam(), 
		};
	}

	private static Theme Cam()
	{
		bool dark = Native.SystemDark();
		bool flag = Native.SystemTransparencyEnabled();
		DockMaterialSpec dockMaterialSpec = DockMaterial.For(dark, flag);
		LinearGradientBrush linearGradientBrush = VGrad(dockMaterialSpec.PlateFillStops, ensureHitTest: true);
		LinearGradientBrush slideDockBg = (dockMaterialSpec.Acrylic ? VGrad(DockMaterial.SlidePlateFillStops(dockMaterialSpec), ensureHitTest: true) : linearGradientBrush);
		Color rimTop = FromArgb(dockMaterialSpec.RimTopArgb);
		Color rimBottom = FromArgb(dockMaterialSpec.RimBottomArgb);
		return new Theme
		{
			Blur = dockMaterialSpec.Acrylic,
			Glass = true,
			Dark = dark,
			Transparency = flag,
			AccentColor = (int)dockMaterialSpec.AcrylicTintAbgr,
			DockBg = linearGradientBrush,
			SlideDockBg = slideDockBg,
			DockBorder = ArgbBrush(dockMaterialSpec.HairlineArgb),
			RimTop = rimTop,
			RimBottom = rimBottom,
			PlateRim = VGrad(dockMaterialSpec.RimStops),
			TileBg = ArgbBrush(dockMaterialSpec.TileFillArgb),
			TileBorder = null,
			TileHover = ArgbBrush(dockMaterialSpec.TileHoverArgb),
			Fg = ArgbBrush(dockMaterialSpec.FgArgb),
			FgDim = ArgbBrush(dockMaterialSpec.FgDimArgb),
			Track = ArgbBrush(dockMaterialSpec.TrackArgb)
		};
	}

	private static Theme DarkTheme(string bg, string border, bool blur, string tile = "#2E000000", string hover = "#1AFFFFFF")
	{
		return new Theme
		{
			DockBg = B(bg),
			DockBorder = B(border),
			TileBg = B(tile),
			TileHover = B(hover),
			TileBorder = B("#1FFFFFFF"),
			Fg = B("#FFF5F5F7"),
			FgDim = B("#99F5F5F7"),
			Track = B("#33FFFFFF"),
			Blur = blur
		};
	}

	private static Color FromArgb(uint argb)
	{
		return Color.FromArgb((byte)(argb >> 24), (byte)(argb >> 16), (byte)(argb >> 8), (byte)argb);
	}

	public static SolidColorBrush ArgbBrush(uint argb)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush(FromArgb(argb));
		solidColorBrush.Freeze();
		return solidColorBrush;
	}

	private static LinearGradientBrush VGrad((double Offset, uint Argb)[] stops, bool ensureHitTest = false)
	{
		bool flag = !ensureHitTest;
		(double, uint)[] array;
		if (ensureHitTest)
		{
			array = stops;
			for (int i = 0; i < array.Length; i++)
			{
				if (array[i].Item2 >> 24 != 0)
				{
					flag = true;
					break;
				}
			}
		}
		GradientStopCollection gradientStopCollection = new GradientStopCollection(stops.Length);
		array = stops;
		for (int i = 0; i < array.Length; i++)
		{
			var (offset, num) = array[i];
			gradientStopCollection.Add(new GradientStop(FromArgb(flag ? num : 16777216u), offset));
		}
		LinearGradientBrush linearGradientBrush = new LinearGradientBrush(gradientStopCollection, new Point(0.0, 0.0), new Point(0.0, 1.0));
		linearGradientBrush.Freeze();
		return linearGradientBrush;
	}

	public static SolidColorBrush B(string hex)
	{
		SolidColorBrush solidColorBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
		solidColorBrush.Freeze();
		return solidColorBrush;
	}
}
