using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using KutiDock.Core;
using KutiDock.Mac.Core;
using KutiDock.Mac.Interop;
using KutiDock.Tiles;

namespace KutiDock;

internal static class V170SelfTest
{
	public const string FullscreenArg = "--tam-ekran-testi";

	public const string SearchArg = "--arama-testi";

	public const string MenuArg = "--menu-testi";

	private static void Save(string name, StringBuilder sb)
	{
		try
		{
			File.WriteAllText(Path.Combine(Path.GetTempPath(), name), sb.ToString());
		}
		catch (Exception)
		{
		}
	}

	public static int Fullscreen()
	{
		StringBuilder stringBuilder = new StringBuilder();
		try
		{
			nint foregroundWindow = NativeMethods.GetForegroundWindow();
			stringBuilder.AppendLine("on plan: " + ((foregroundWindow == IntPtr.Zero) ? "yok" : NativeMethods.GetClassName(foregroundWindow)));
			foreach (Display item in Displays.All())
			{
				Box monitor = new Box(item.Bounds.Left, item.Bounds.Top, item.Bounds.Right, item.Bounds.Bottom);
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(29, 9, stringBuilder2);
				handler.AppendFormatted(item.DeviceName);
				handler.AppendLiteral(" ");
				handler.AppendFormatted(item.IsPrimary ? "(ana) " : "");
				handler.AppendLiteral("[");
				handler.AppendFormatted(monitor.Left);
				handler.AppendLiteral(",");
				handler.AppendFormatted(monitor.Top);
				handler.AppendLiteral(",");
				handler.AppendFormatted(monitor.Right);
				handler.AppendLiteral(",");
				handler.AppendFormatted(monitor.Bottom);
				handler.AppendLiteral("] x");
				handler.AppendFormatted(item.Scale, "0.00");
				handler.AppendLiteral(": tam ekran pencere=");
				handler.AppendFormatted(ZOrderScan.Covered(monitor));
				handler.AppendLiteral(" ");
				handler.AppendFormatted(ZOrderScan.Describe(monitor));
				stringBuilder2.AppendLine(ref handler);
			}
		}
		catch (Exception ex)
		{
			stringBuilder.AppendLine("HATA: " + ex);
		}
		Save("kutidock-tam-ekran-testi.txt", stringBuilder);
		return 0;
	}

	public static async Task<int> Search(string[] args)
	{
		StringBuilder sb = new StringBuilder();
		List<string> list = args.Skip(1).ToList();
		if (list.Count == 0)
		{
			list.AddRange(new string[5] { "ses", "word", "belge", "bluetooth", "hesap" });
		}
		foreach (string item in list)
		{
			StringBuilder stringBuilder = sb;
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(6, 1, stringBuilder);
			handler.AppendLiteral("=== '");
			handler.AppendFormatted(item);
			handler.AppendLiteral("'");
			stringBuilder2.AppendLine(ref handler);
			try
			{
				foreach (QuickHit item2 in WindowsSearch.Apps(item, 8))
				{
					stringBuilder = sb;
					StringBuilder stringBuilder3 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(12, 1, stringBuilder);
					handler.AppendLiteral("  UYGULAMA  ");
					handler.AppendFormatted(item2.Name);
					stringBuilder3.AppendLine(ref handler);
				}
				foreach (QuickHit item3 in WindowsSearch.Settings(item, 6))
				{
					stringBuilder = sb;
					StringBuilder stringBuilder4 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(16, 2, stringBuilder);
					handler.AppendLiteral("  AYAR      ");
					handler.AppendFormatted(item3.Name);
					handler.AppendLiteral("  (");
					handler.AppendFormatted(item3.Detail);
					handler.AppendLiteral(")");
					stringBuilder4.AppendLine(ref handler);
				}
				List<QuickHit> list2 = await WindowsSearch.FilesAsync(item, 8);
				foreach (QuickHit item4 in list2)
				{
					stringBuilder = sb;
					StringBuilder stringBuilder5 = stringBuilder;
					handler = new StringBuilder.AppendInterpolatedStringHandler(7, 3, stringBuilder);
					handler.AppendLiteral("  ");
					handler.AppendFormatted((item4.Kind == HitKind.App) ? "UYGULAMA*" : "DOSYA    ");
					handler.AppendLiteral(" ");
					handler.AppendFormatted(item4.Name);
					handler.AppendLiteral("  [");
					handler.AppendFormatted((item4.Kind == HitKind.App) ? item4.Target : item4.Detail);
					handler.AppendLiteral("]");
					stringBuilder5.AppendLine(ref handler);
				}
				if (list2.Count == 0)
				{
					sb.AppendLine("  DOSYA     (dizinde sonuc yok)");
				}
			}
			catch (Exception ex)
			{
				sb.AppendLine("  HATA: " + ex.GetType().Name + " " + ex.Message);
			}
		}
		Save("kutidock-arama-testi.txt", sb);
		return 0;
	}

	public static async Task<int> Menu()
	{
		StringBuilder sb = new StringBuilder();
		HashSet<int> before = (from p in Process.GetProcessesByName("Notepad")
			select p.Id).ToHashSet();
		nint note = IntPtr.Zero;
		try
		{
			Process.Start(new ProcessStartInfo("notepad.exe")
			{
				UseShellExecute = true
			})?.Dispose();
			for (int i = 0; i < 80; i++)
			{
				if (note != IntPtr.Zero)
				{
					break;
				}
				await Task.Delay(100);
				foreach (nint item in Native.TaskbarWindows(IntPtr.Zero))
				{
					if (NativeMethods.GetClassName(item) == "Notepad")
					{
						note = item;
						break;
					}
				}
			}
			sb.AppendLine("notepad penceresi: " + (note != IntPtr.Zero));
			if (note != IntPtr.Zero)
			{
				await Task.Delay(600);
				AboutInfo aboutInfo = MenuCommands.About(note, "Not Defteri");
				sb.AppendLine("hakkinda: " + string.Join(" | ", aboutInfo.Lines()));
				sb.AppendLine("dosya konumu gosterilebilir: " + aboutInfo.CanReveal(File.Exists));
				Clipboard.SetText("KUTI-TEST-1");
				bool paste = await MenuCommands.SendShortcutAsync(note, "Ctrl+V", desktop: false);
				await Task.Delay(300);
				Clipboard.SetText("bos");
				bool all = await MenuCommands.SendShortcutAsync(note, "Ctrl+A", desktop: false);
				bool copy = await MenuCommands.SendShortcutAsync(note, "Ctrl+C", desktop: false);
				await Task.Delay(300);
				string text = "";
				try
				{
					text = Clipboard.GetText();
				}
				catch (Exception)
				{
				}
				StringBuilder stringBuilder = sb;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(44, 5, stringBuilder);
				handler.AppendLiteral("yapistir=");
				handler.AppendFormatted(paste);
				handler.AppendLiteral(" tumunu-sec=");
				handler.AppendFormatted(all);
				handler.AppendLiteral(" kopyala=");
				handler.AppendFormatted(copy);
				handler.AppendLiteral(" panoda='");
				handler.AppendFormatted(text);
				handler.AppendLiteral("' -> ");
				handler.AppendFormatted((text == "KUTI-TEST-1") ? "GECTI" : "KALDI");
				stringBuilder2.AppendLine(ref handler);
				Clipboard.SetText("bos");
				bool cut = await MenuCommands.SendShortcutAsync(note, "Ctrl+X", desktop: false);
				await Task.Delay(300);
				try
				{
					text = Clipboard.GetText();
				}
				catch (Exception)
				{
					text = "";
				}
				stringBuilder = sb;
				StringBuilder stringBuilder3 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(18, 3, stringBuilder);
				handler.AppendLiteral("kes=");
				handler.AppendFormatted(cut);
				handler.AppendLiteral(" panoda='");
				handler.AppendFormatted(text);
				handler.AppendLiteral("' -> ");
				handler.AppendFormatted((text == "KUTI-TEST-1") ? "GECTI" : "KALDI");
				stringBuilder3.AppendLine(ref handler);
			}
			string tmp = Path.Combine(Path.GetTempPath(), "kutidock-menu-testi.txt.tmp");
			File.WriteAllText(tmp, "x");
			HashSet<nint> explorersBefore = (from h in Native.TaskbarWindows(IntPtr.Zero)
				where NativeMethods.GetClassName(h) == "CabinetWClass"
				select h).ToHashSet();
			sb.AppendLine("dosya konumu: " + MenuCommands.Reveal(tmp));
			await Task.Delay(1500);
			foreach (nint item2 in from h in Native.TaskbarWindows(IntPtr.Zero)
				where NativeMethods.GetClassName(h) == "CabinetWClass" && !explorersBefore.Contains(h)
				select h)
			{
				Native.PostMessage(item2, 16u, IntPtr.Zero, IntPtr.Zero);
			}
			try
			{
				File.Delete(tmp);
			}
			catch (Exception)
			{
			}
		}
		catch (Exception ex4)
		{
			sb.AppendLine("HATA: " + ex4);
		}
		finally
		{
			foreach (Process item3 in from p in Process.GetProcessesByName("Notepad")
				where !before.Contains(p.Id)
				select p)
			{
				try
				{
					item3.Kill();
				}
				catch (Exception)
				{
				}
			}
		}
		Save("kutidock-menu-testi.txt", sb);
		return 0;
	}
}
