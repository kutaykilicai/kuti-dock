using System;

namespace KutiDock.Core;

public static class MenuBarGlass
{
	public const double BarHeightDip = 26.0;

	public const double FlyoutCornerRadius = 12.0;

	public const double ControlPanelCornerRadius = 16.0;

	public const double MenuFontSize = 13.0;

	public const double LabelFontSize = 12.0;

	public const string FontFamilyName = "Segoe UI Variable Text, Segoe UI";

	public const uint AccentRgb = 4278879487u;

	public static MenuBarGlassSpec For(bool dark, bool transparencyEnabled)
	{
		if (dark)
		{
			uint num = 4279638306u;
			uint num2 = 4279901478u;
			uint num3 = DockMaterial.ToAbgr(212, 20, 24, 34);
			(double, uint)[] barFillStops = ((!transparencyEnabled) ? new(double, uint)[2]
			{
				(0.0, num),
				(1.0, num)
			} : new(double, uint)[3]
			{
				(0.0, 385875967u),
				(0.35, 437129496u),
				(1.0, 470423083u)
			});
			(double, uint)[] array = ((!transparencyEnabled) ? new(double, uint)[2]
			{
				(0.0, num2),
				(1.0, num2)
			} : new(double, uint)[3]
			{
				(0.0, 419430399u),
				(0.4, 370020632u),
				(1.0, 336233727u)
			});
			(double, uint)[] popupSlideFillStops = (transparencyEnabled ? CompositeStopsOverTint(array, AbgrToArgb(num3)) : array);
			return new MenuBarGlassSpec(Dark: true, transparencyEnabled, transparencyEnabled ? 3005227560u : 0u, transparencyEnabled ? DockMaterial.ToAbgr(206, 14, 17, 24) : 0u, transparencyEnabled ? 1577980184u : num, barFillStops, num, 1124073471u, 620756991u, 939985166u, 251658239u, 856327423u, 553648127u, 1157627903u, 3423241471u, uint.MaxValue, 3959422975u, 3657433087u, 4278879487u, 4278879487u, transparencyEnabled ? num3 : 0u, array, popupSlideFillStops, num2, 956301311u, 1895825407u, 486539263u, 772213006u, 318767103u, 318767103u, 856327423u, 922746879u, 1299740800u, 4278879487u);
		}
		uint num4 = 4294112504u;
		uint num5 = 4294244090u;
		uint num6 = DockMaterial.ToAbgr(204, 245, 247, 250);
		(double, uint)[] barFillStops2 = ((!transparencyEnabled) ? new(double, uint)[2]
		{
			(0.0, num4),
			(1.0, num4)
		} : new(double, uint)[3]
		{
			(0.0, 1509949439u),
			(0.35, 620099578u),
			(1.0, 369788159u)
		});
		(double, uint)[] array2 = ((!transparencyEnabled) ? new(double, uint)[2]
		{
			(0.0, num5),
			(1.0, num5)
		} : new(double, uint)[3]
		{
			(0.0, 1728053247u),
			(0.4, 620099578u),
			(1.0, 302679295u)
		});
		(double, uint)[] popupSlideFillStops2 = (transparencyEnabled ? CompositeStopsOverTint(array2, AbgrToArgb(num6)) : array2);
		return new MenuBarGlassSpec(Dark: false, transparencyEnabled, transparencyEnabled ? 3220370165u : 0u, transparencyEnabled ? DockMaterial.ToAbgr(208, 245, 247, 250) : 0u, transparencyEnabled ? 1257633786u : num4, barFillStops2, num4, 3875536895u, 2583691263u, 1392508927u, 2164260863u, 722109695u, 603979776u, 1023410176u, 3423241471u, 4279637528u, 3944093208u, 3642103320u, 4278879487u, 4278879487u, transparencyEnabled ? num6 : 0u, array2, popupSlideFillStops2, num5, 637534208u, 3875536895u, 1090519039u, 1509949439u, 2298478591u, 1728053247u, 722109695u, 603979776u, 1031305344u, 4278879487u);
	}

	public static uint WorstCaseBarBackground(bool dark, bool transparencyEnabled = true)
	{
		MenuBarGlassSpec menuBarGlassSpec = For(dark, transparencyEnabled);
		if (!transparencyEnabled)
		{
			return menuBarGlassSpec.OpaqueFillArgb;
		}
		uint bgRgb = (dark ? uint.MaxValue : 4278190080u);
		uint bgRgb2 = DockMaterial.Over(menuBarGlassSpec.DwmBackdropTintArgb, bgRgb);
		bgRgb2 = DockMaterial.Over(menuBarGlassSpec.GlassTintArgb, bgRgb2);
		return DockMaterial.Over(SampleGradient(menuBarGlassSpec.BarFillStops, 0.5), bgRgb2);
	}

	public static uint WorstCasePillBackground(bool dark, MenuBarPillState state, bool transparencyEnabled = true)
	{
		MenuBarGlassSpec menuBarGlassSpec = For(dark, transparencyEnabled);
		uint bgRgb = WorstCaseBarBackground(dark, transparencyEnabled);
		uint num = DockMaterial.Over(menuBarGlassSpec.PillFillArgb, bgRgb);
		return state switch
		{
			MenuBarPillState.Hover => DockMaterial.Over(menuBarGlassSpec.PillHoverArgb, num), 
			MenuBarPillState.Active => DockMaterial.Over(menuBarGlassSpec.PillActiveArgb, num), 
			_ => num, 
		};
	}

	public static uint WorstCasePopupBackground(bool dark, bool transparencyEnabled = true)
	{
		MenuBarGlassSpec menuBarGlassSpec = For(dark, transparencyEnabled);
		if (!transparencyEnabled)
		{
			return menuBarGlassSpec.PopupOpaqueFillArgb;
		}
		uint bgRgb = (dark ? uint.MaxValue : 4278190080u);
		uint bgRgb2 = DockMaterial.Over(AbgrToArgb(menuBarGlassSpec.PopupAcrylicTintAbgr), bgRgb);
		return DockMaterial.Over(SampleGradient(menuBarGlassSpec.PopupFillStops, 0.45), bgRgb2);
	}

	public static bool DarkFromPersonalize(object? systemUsesLightTheme, object? appsUseLightTheme = null)
	{
		return DockMaterial.DarkFromRegistryValue(systemUsesLightTheme ?? appsUseLightTheme);
	}

	public static bool TransparencyFromPersonalize(object? enableTransparency)
	{
		return DockMaterial.TransparencyFromRegistryValue(enableTransparency);
	}

	private static (double Offset, uint Argb)[] CompositeStopsOverTint((double Offset, uint Argb)[] stops, uint tintArgb)
	{
		(double, uint)[] array = new(double, uint)[stops.Length];
		for (int i = 0; i < stops.Length; i++)
		{
			array[i] = (stops[i].Offset, DockMaterial.OverArgb(stops[i].Argb, tintArgb));
		}
		return array;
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
}
