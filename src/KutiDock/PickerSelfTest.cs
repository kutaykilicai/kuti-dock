using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using KutiDock.Core;

namespace KutiDock;

internal static class PickerSelfTest
{
	public const string Arg = "--pencere-secici-testi";

	public static int Run(string[] args)
	{
		List<string> lines = new List<string>();
		bool ok = true;
		try
		{
			Dictionary<string, List<nint>> dictionary = new Dictionary<string, List<nint>>();
			foreach (nint item in Native.TaskbarWindows(IntPtr.Zero))
			{
				Native.GetWindowThreadProcessId(item, out var pid);
				string text = Native.ProcessPath(pid);
				if (text != null)
				{
					bool packaged = Path.GetFileName(text).Equals("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase) || text.Contains("\\WindowsApps\\", StringComparison.OrdinalIgnoreCase);
					string key = AppGrouping.WindowKey(text, Native.AppUserModelId(item), packaged);
					if (!dictionary.TryGetValue(key, out var value))
					{
						value = (dictionary[key] = new List<nint>());
					}
					value.Add(item);
				}
			}
			foreach (KeyValuePair<string, List<nint>> item2 in dictionary)
			{
				item2.Deconstruct(out var key2, out var value2);
				string path = key2;
				List<nint> list2 = value2.Where(Native.IsWindowVisible).ToList();
				AppClick appClick = WindowPicker.Decide(list2.Count, oneIsInFront: false);
				lines.Add($"{Path.GetFileName(path)}: {list2.Count} pencere -> {appClick}");
				if (list2.Count <= 1)
				{
					continue;
				}
				foreach (nint item3 in list2)
				{
					lines.Add($"    kart: {WindowPicker.CardTitle(Native.WindowTitle(item3))} [{Native.ClassName(item3)}]");
				}
				Check($"{Path.GetFileName(path)}: tıklama seçiciyi açar, {list2.Count} kart", appClick == AppClick.Picker && WindowPicker.Decide(list2.Count, oneIsInFront: true) == AppClick.Picker);
			}
			int num = dictionary.Values.SelectMany((List<nint> w) => w).Count((nint h) => Native.ClassName(h) == "CabinetWClass");
			List<nint> source = dictionary.FirstOrDefault((KeyValuePair<string, List<nint>> g) => g.Key.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase)).Value ?? new List<nint>();
			Check("Gezgin pencereleri ayrı kart", source.Count((nint h) => Native.ClassName(h) == "CabinetWClass") == num, $"{num} Gezgin penceresi");
			if (num >= 2)
			{
				lines.Add($"GEZGIN: {num} pencere açık, seçici {num} kart listeler");
			}
			else
			{
				lines.Add("GEZGIN: 2'den az Gezgin penceresi açık, iki pencereli durum canlı denenemedi");
			}
		}
		catch (Exception ex)
		{
			Check("beklenmeyen hata", pass: false, ex.GetType().Name + ": " + ex.Message);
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
