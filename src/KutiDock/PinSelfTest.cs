using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KutiDock.Core;

namespace KutiDock;

internal static class PinSelfTest
{
	public const string Arg = "--sabitleme-testi";

	public static int Run(string[] args)
	{
		List<string> lines = new List<string>();
		bool ok = true;
		string text = Path.Combine(Path.GetTempPath(), "kutidock-sabitleme-testi-" + Guid.NewGuid().ToString("N").Substring(0, 8));
		try
		{
			PinFolder pinFolder = new PinFolder(Path.Combine(text, "TaskBar"), Path.Combine(text, "kaldirilan"));
			string notepad = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "notepad.exe");
			string text2 = pinFolder.AddNew("Not Defteri", delegate(string p)
			{
				ShellIcons.CreateLink(p, notepad);
			}, int.MaxValue);
			Check("exe'ye kısayol yazıldı", text2 != null && File.Exists(text2));
			Check("kısayol hedefi exe", text2 != null && string.Equals(ShellIcons.LinkTarget(text2), notepad, StringComparison.OrdinalIgnoreCase), (text2 == null) ? "" : (ShellIcons.LinkTarget(text2) ?? "null"));
			string text3 = pinFolder.AddNew("Windows", delegate(string p)
			{
				ShellIcons.CreateLink(p, Environment.GetFolderPath(Environment.SpecialFolder.Windows));
			}, int.MaxValue);
			Check("klasöre kısayol yazıldı", text3 != null && File.Exists(text3));
			string text4 = pinFolder.AddNew("Hesap Makinesi", delegate(string p)
			{
				ShellIcons.CreateLink(p, "shell:AppsFolder\\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App");
			}, 0);
			string text5 = ((text4 == null) ? null : ShellIcons.LinkAppsFolderAumid(text4));
			Check("Mağaza uygulaması kısayolu AUMID'i", text4 != null && string.Equals(text5, "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", StringComparison.OrdinalIgnoreCase), text5 ?? "null");
			if (text4 != null)
			{
				Check("Mağaza anahtarı pencere anahtarıyla aynı", AppGrouping.SameKey(AppGrouping.PinnedKey(text4, null, "", null, text5), AppGrouping.WindowKey("C:\\x\\CalculatorApp.exe", "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", packaged: true)));
			}
			List<string> values = pinFolder.Ordered().Select(Path.GetFileNameWithoutExtension).ToList();
			Check("başa ekleme sırası", string.Join(",", values) == ((text4 != null) ? "Hesap Makinesi,Not Defteri,Windows" : "Not Defteri,Windows"), string.Join(",", values));
			if (text2 != null)
			{
				pinFolder.Move(text2, int.MaxValue);
			}
			values = pinFolder.Ordered().Select(Path.GetFileNameWithoutExtension).ToList();
			Check("sıralama (sona taşıma)", values.LastOrDefault() == "Not Defteri", string.Join(",", values));
			List<string> list = PinFolder.Shortcuts(new string[1] { Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu) }).Take(400).ToList();
			string text6 = list.FirstOrDefault((string l) => ShellIcons.LinkTarget(l) != null);
			if (text6 != null)
			{
				string text7 = PinFolder.FindShortcut(ShellIcons.LinkTarget(text6).ToLowerInvariant(), list, (string l) => AppGrouping.PinnedKey(l, ShellIcons.LinkTarget(l), null, null));
				Check("Başlat menüsü kısayolu bulundu", text7 != null, Path.GetFileName(text7 ?? "yok"));
				if (text7 != null)
				{
					string item = pinFolder.AddCopy(text7, 1);
					Check("kısayol kopyası 2. sırada", pinFolder.Ordered().IndexOf(item) == 1);
				}
			}
			if (text3 != null)
			{
				string text8 = pinFolder.Remove(text3);
				Check("kaldırma: yedeğe taşındı", text8 != null && File.Exists(text8) && !File.Exists(text3));
			}
			lines.Add("son sıra: " + string.Join(", ", pinFolder.Ordered().Select(Path.GetFileName)));
			foreach (string item2 in new PinFolder(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Microsoft\\Internet Explorer\\Quick Launch\\User Pinned\\TaskBar"), Path.Combine(text, "kullanilmaz")).Ordered())
			{
				string text9 = ShellIcons.LinkTarget(item2);
				var (arguments, linkAumid) = ShellIcons.LinkIdentity(item2);
				lines.Add("sabit: " + Path.GetFileName(item2) + " -> " + AppGrouping.PinnedKey(item2, text9, arguments, linkAumid, (text9 == null) ? ShellIcons.LinkAppsFolderAumid(item2) : null));
			}
		}
		catch (Exception ex)
		{
			Check("beklenmeyen hata", pass: false, ex.GetType().Name + ": " + ex.Message);
		}
		finally
		{
			try
			{
				Directory.Delete(text, recursive: true);
			}
			catch (Exception)
			{
			}
		}
		lines.Add(ok ? "SONUC: GECTI" : "SONUC: KALDI");
		try
		{
			if (args.Length > 1)
			{
				File.WriteAllLines(args[1], lines);
			}
		}
		catch (Exception)
		{
		}
		return (!ok) ? 1 : 0;
		void Check(string name, bool pass, string detail = "")
		{
			ok &= pass;
			lines.Add((pass ? "GECTI" : "KALDI") + "  " + name + ((detail.Length > 0) ? ("  (" + detail + ")") : ""));
		}
	}
}
