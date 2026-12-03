using System;

namespace KutiDock.Core;

public static class DockMaterial
{
	public static uint ToAbgr(byte a, byte r, byte g, byte b)
	{
		return (uint)((a << 24) | (b << 16) | (g << 8) | r);
	}

	public static uint PopupFillArgb(bool dark)
	{
		if (!dark)
		{
			return 4293849332u;
		}
		return 4280032804u;
	}

	public static DockMaterialSpec For(bool dark, bool transparencyEnabled)
	{
		uint num = (dark ? ToAbgr(194, 20, 24, 34) : ToAbgr(204, 246, 247, 250));
		(double, uint)[] plateFillStops = ((!transparencyEnabled) ? new(double, uint)[2]
		{
			(0.0, PopupFillArgb(dark)),
			(1.0, PopupFillArgb(dark))
		} : ((!dark) ? new(double, uint)[3]
		{
			(0.0, 1946157055u),
			(0.45, 16777215u),
			(1.0, 269124863u)
		} : new(double, uint)[3]
		{
			(0.0, 352321535u),
			(0.45, 16777215u),
			(1.0, 336233727u)
		}));
		if (!dark)
		{
			return new DockMaterialSpec(transparencyEnabled, transparencyEnabled ? num : 0u, plateFillStops, 570425344u, new(double, uint)[3]
			{
				(0.0, 3875536895u),
				(0.35, 1728053247u),
				(1.0, 1090519039u)
			}, 251658240u, 436207616u, 4280032286u, 3424394270u, 603979776u);
		}
		return new DockMaterialSpec(transparencyEnabled, transparencyEnabled ? num : 0u, plateFillStops, 1711276032u, new(double, uint)[3]
		{
			(0.0, 2164260863u),
			(0.35, 721420287u),
			(1.0, 452984831u)
		}, 637534208u, 536870911u, uint.MaxValue, 3439329279u, 1090519039u);
	}

	public static double RelativeLuminance(uint rgb)
	{
		double num = Lin((byte)(rgb >> 16));
		double num2 = Lin((byte)(rgb >> 8));
		double num3 = Lin((byte)rgb);
		return 0.2126 * num + 0.7152 * num2 + 0.0722 * num3;
		static double Lin(byte c)
		{
			double num4 = (double)(int)c / 255.0;
			if (!(num4 <= 0.03928))
			{
				return Math.Pow((num4 + 0.055) / 1.055, 2.4);
			}
			return num4 / 12.92;
		}
	}

	public static uint OverArgb(uint fgArgb, uint bgArgb)
	{
		double af = (double)((fgArgb >> 24) & 0xFF) / 255.0;
		double ab = (double)((bgArgb >> 24) & 0xFF) / 255.0;
		double aOut = af + ab * (1.0 - af);
		if (aOut <= 0.0)
		{
			return 0u;
		}
		return (uint)(((byte)Math.Clamp(Math.Round(aOut * 255.0), 0.0, 255.0) << 24) | (Blend(16) << 16) | (Blend(8) << 8) | Blend(0));
		byte Blend(int shift)
		{
			double num = (fgArgb >> shift) & 0xFF;
			double num2 = (bgArgb >> shift) & 0xFF;
			return (byte)Math.Clamp(Math.Round((num * af + num2 * ab * (1.0 - af)) / aOut), 0.0, 255.0);
		}
	}

	public static (double Offset, uint Argb)[] SlidePlateFillStops(DockMaterialSpec spec)
	{
		if (!spec.Acrylic || spec.AcrylicTintAbgr >> 24 == 0)
		{
			return spec.PlateFillStops;
		}
		uint bgArgb = AbgrToArgb(spec.AcrylicTintAbgr);
		(double, uint)[] array = new(double, uint)[spec.PlateFillStops.Length];
		for (int i = 0; i < array.Length; i++)
		{
			var (item, fgArgb) = spec.PlateFillStops[i];
			array[i] = (item, OverArgb(fgArgb, bgArgb));
		}
		return array;
	}

	public static uint Over(uint fgArgb, uint bgRgb)
	{
		return OverArgb(fgArgb, 0xFF000000u | (bgRgb & 0xFFFFFF));
	}

	public static double Contrast(uint fgRgb, uint bgRgb)
	{
		double val = RelativeLuminance(fgRgb);
		double val2 = RelativeLuminance(bgRgb);
		double num = Math.Max(val, val2);
		double num2 = Math.Min(val, val2);
		return (num + 0.05) / (num2 + 0.05);
	}

	public static uint WorstCaseTextBackground(bool dark)
	{
		DockMaterialSpec dockMaterialSpec = For(dark, transparencyEnabled: true);
		uint bgRgb = (dark ? uint.MaxValue : 4278190080u);
		return Over(bgRgb: Over(bgRgb: Over(AbgrToArgb(dockMaterialSpec.AcrylicTintAbgr), bgRgb), fgArgb: dockMaterialSpec.TileFillArgb), fgArgb: SampleGradient(dockMaterialSpec.PlateFillStops, 0.3));
	}

	private static uint AbgrToArgb(uint abgr)
	{
		return (abgr & 0xFF00FF00u) | ((abgr & 0xFF0000) >> 16) | ((abgr & 0xFF) << 16);
	}

	private static uint SampleGradient((double Offset, uint Argb)[] stops, double offset)
	{
		if (stops.Length == 0)
		{
			return 0u;
		}
		if (offset <= stops[0].Offset || stops.Length == 1)
		{
			return stops[0].Argb;
		}
		for (int i = 1; i < stops.Length; i++)
		{
			double t;
			uint a0;
			uint a1;
			if (offset <= stops[i].Offset)
			{
				double num = stops[i].Offset - stops[i - 1].Offset;
				t = ((num <= 0.0) ? 0.0 : ((offset - stops[i - 1].Offset) / num));
				a0 = stops[i - 1].Argb;
				a1 = stops[i].Argb;
				return (uint)((Lerp(24) << 24) | (Lerp(16) << 16) | (Lerp(8) << 8) | Lerp(0));
			}
			byte Lerp(int shift)
			{
				double num2 = (a0 >> shift) & 0xFF;
				double num3 = (a1 >> shift) & 0xFF;
				return (byte)Math.Clamp(Math.Round(num2 + (num3 - num2) * t), 0.0, 255.0);
			}
		}
		return stops[^1].Argb;
	}

	public static bool DarkFromRegistryValue(object? v)
	{
		if (v is int num)
		{
			return num != 1;
		}
		return true;
	}

	public static bool TransparencyFromRegistryValue(object? v)
	{
		if (v is int num)
		{
			return num != 0;
		}
		return true;
	}
}
