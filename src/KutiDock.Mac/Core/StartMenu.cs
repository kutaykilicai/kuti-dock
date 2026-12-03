using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using KutiDock.Mac.Interop;

namespace KutiDock.Mac.Core;

internal static class StartMenu
{
	public const string Target = "gravitone:start";

	private const byte VK_X = 88;

	private static readonly HashSet<string> StartProcesses = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "StartMenuExperienceHost", "SearchHost", "SearchApp" };

	private static BitmapSource? _icon;

	public static BitmapSource Icon => _icon ?? (_icon = CreateIcon());

	public static bool IsTarget(string target)
	{
		if (!string.Equals(target, "gravitone:start", StringComparison.OrdinalIgnoreCase))
		{
			return string.Equals(target, "windock:start", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static DockItemConfig CreateConfig()
	{
		return new DockItemConfig
		{
			Name = "Start",
			Target = "gravitone:start"
		};
	}

	public static void Toggle()
	{
		PressKeys(91);
	}

	public static void ShowQuickLinkMenu()
	{
		PressKeys(91, 88);
	}

	public static bool IsOpen(nint foreground)
	{
		if (foreground == IntPtr.Zero)
		{
			return false;
		}
		NativeMethods.GetWindowThreadProcessId(foreground, out var processId);
		try
		{
			using Process process = Process.GetProcessById((int)processId);
			return StartProcesses.Contains(process.ProcessName);
		}
		catch (Exception)
		{
			return false;
		}
	}

	private static void PressKeys(params byte[] keys)
	{
		for (int i = 0; i < keys.Length; i++)
		{
			NativeMethods.keybd_event(keys[i], 0, 0u, UIntPtr.Zero);
		}
		for (int num = keys.Length - 1; num >= 0; num--)
		{
			NativeMethods.keybd_event(keys[num], 0, 2u, UIntPtr.Zero);
		}
	}

	private static BitmapSource CreateIcon()
	{
		double num = 225.28;
		double num2 = (256.0 - num) / 2.0;
		double num3 = num * 0.225;
		double num4 = num * 0.2;
		double num5 = num * 0.035;
		double num6 = 128.0 - num4 - num5 / 2.0;
		DrawingVisual drawingVisual = new DrawingVisual();
		using (DrawingContext drawingContext = drawingVisual.RenderOpen())
		{
			LinearGradientBrush brush = new LinearGradientBrush(Color.FromRgb(59, 176, byte.MaxValue), Color.FromRgb(0, 95, 212), 90.0);
			drawingContext.DrawRoundedRectangle(brush, null, new Rect(num2, num2, num, num), num3, num3);
			for (int i = 0; i < 2; i++)
			{
				for (int j = 0; j < 2; j++)
				{
					drawingContext.DrawRoundedRectangle(rectangle: new Rect(num6 + (double)j * (num4 + num5), num6 + (double)i * (num4 + num5), num4, num4), brush: Brushes.White, pen: null, radiusX: num4 * 0.06, radiusY: num4 * 0.06);
				}
			}
		}
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(256, 256, 96.0, 96.0, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(drawingVisual);
		renderTargetBitmap.Freeze();
		return renderTargetBitmap;
	}
}
