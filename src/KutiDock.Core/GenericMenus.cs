using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace KutiDock.Core;

public static class GenericMenus
{
	public static readonly MenuSpec Go = new MenuSpec("Git", new _003C_003Ez__ReadOnlyArray<MenuEntry>(new MenuEntry[7]
	{
		new MenuEntry("Masaüstü", MenuCommand.Open, "shell:Desktop"),
		new MenuEntry("Belgeler", MenuCommand.Open, "shell:Personal"),
		new MenuEntry("İndirilenler", MenuCommand.Open, "shell:Downloads"),
		new MenuEntry("Resimler", MenuCommand.Open, "shell:My Pictures"),
		MenuEntry.Separator,
		new MenuEntry("Bu Bilgisayar", MenuCommand.Open, "shell:MyComputerFolder"),
		new MenuEntry("Geri Dönüşüm Kutusu", MenuCommand.Open, "shell:RecycleBinFolder")
	}));

	public static MenuSpec AppMenu(string app)
	{
		return new MenuSpec(app, new _003C_003Ez__ReadOnlyArray<MenuEntry>(new MenuEntry[7]
		{
			new MenuEntry(app + " hakkında…", MenuCommand.About),
			new MenuEntry("Dosya konumunu göster", MenuCommand.Reveal),
			MenuEntry.Separator,
			new MenuEntry(app + " uygulamasını gizle", MenuCommand.Hide),
			new MenuEntry("Diğerlerini gizle", MenuCommand.HideOthers),
			MenuEntry.Separator,
			new MenuEntry(app + " uygulamasından çık", MenuCommand.Quit, null, "Alt+F4")
		}));
	}

	public static List<MenuSpec> For(string app, bool desktop, bool explorer)
	{
		MenuSpec menuSpec = new MenuSpec("Yardım", new _003C_003Ez__ReadOnlyArray<MenuEntry>(new MenuEntry[2]
		{
			MenuEntry.Key(app + " yardımı", "F1"),
			new MenuEntry("Windows'ta ara", MenuCommand.Keys, "Win+S")
		}));
		List<MenuSpec> list;
		if (desktop)
		{
			int num = 3;
			list = new List<MenuSpec>(num);
			CollectionsMarshal.SetCount(list, num);
			Span<MenuSpec> span = CollectionsMarshal.AsSpan(list);
			int num2 = 0;
			span[num2] = new MenuSpec("Dosya", new _003C_003Ez__ReadOnlyArray<MenuEntry>(new MenuEntry[2]
			{
				new MenuEntry("Yeni Gezgin penceresi", MenuCommand.Open, "explorer"),
				new MenuEntry("Geri Dönüşüm Kutusu", MenuCommand.Open, "shell:RecycleBinFolder")
			}));
			num2++;
			span[num2] = Go;
			num2++;
			span[num2] = menuSpec;
			num2++;
			return list;
		}
		list = new List<MenuSpec>();
		list.Add(new MenuSpec("Dosya", new _003C_003Ez__ReadOnlyArray<MenuEntry>(new MenuEntry[7]
		{
			MenuEntry.Key("Yeni pencere", "Ctrl+N"),
			MenuEntry.Key("Aç…", "Ctrl+O"),
			MenuEntry.Separator,
			MenuEntry.Key("Kaydet", "Ctrl+S"),
			MenuEntry.Key("Yazdır…", "Ctrl+P"),
			MenuEntry.Separator,
			new MenuEntry("Pencereyi kapat", MenuCommand.CloseWindow)
		})));
		list.Add(new MenuSpec("Düzen", new _003C_003Ez__ReadOnlyArray<MenuEntry>(new MenuEntry[9]
		{
			MenuEntry.Key("Geri al", "Ctrl+Z"),
			MenuEntry.Key("Yinele", "Ctrl+Y"),
			MenuEntry.Separator,
			MenuEntry.Key("Kes", "Ctrl+X"),
			MenuEntry.Key("Kopyala", "Ctrl+C"),
			MenuEntry.Key("Yapıştır", "Ctrl+V"),
			MenuEntry.Key("Tümünü seç", "Ctrl+A"),
			MenuEntry.Separator,
			MenuEntry.Key("Bul…", "Ctrl+F")
		})));
		list.Add(new MenuSpec("Görüntü", new _003C_003Ez__ReadOnlyArray<MenuEntry>(new MenuEntry[5]
		{
			MenuEntry.Key("Tam ekran", "F11"),
			MenuEntry.Separator,
			MenuEntry.Key("Yakınlaştır", "Ctrl+Plus"),
			MenuEntry.Key("Uzaklaştır", "Ctrl+Minus"),
			MenuEntry.Key("Gerçek boyut", "Ctrl+0")
		})));
		List<MenuSpec> list2 = list;
		if (explorer)
		{
			list2.Add(Go);
		}
		list2.Add(new MenuSpec("Pencere", new _003C_003Ez__ReadOnlyArray<MenuEntry>(new MenuEntry[7]
		{
			new MenuEntry("Küçült", MenuCommand.Minimize),
			new MenuEntry("Büyüt / eski boyut", MenuCommand.Zoom),
			MenuEntry.Separator,
			new MenuEntry("Sola yasla", MenuCommand.Keys, "Win+Left", "Win+Left"),
			new MenuEntry("Sağa yasla", MenuCommand.Keys, "Win+Right", "Win+Right"),
			MenuEntry.Separator,
			new MenuEntry("Tümünü öne getir", MenuCommand.BringAllToFront)
		})));
		list2.Add(menuSpec);
		return list2;
	}

	public static (string Text, string? Shortcut) SplitWin32(string raw)
	{
		string text = null;
		int num = raw.IndexOf('\t');
		if (num >= 0)
		{
			string text2 = raw;
			int num2 = num + 1;
			text = text2.Substring(num2, text2.Length - num2).Trim();
			raw = raw.Substring(0, num);
			if (text.Length == 0)
			{
				text = null;
			}
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < raw.Length; i++)
		{
			char c = raw[i];
			switch (c)
			{
			case '_':
				stringBuilder.Append("__");
				continue;
			case '&':
				if (i + 1 < raw.Length && raw[i + 1] == '&')
				{
					stringBuilder.Append('&');
					i++;
					continue;
				}
				break;
			}
			if (c == '&')
			{
				stringBuilder.Append('_');
			}
			else
			{
				stringBuilder.Append(c);
			}
		}
		return (Text: stringBuilder.ToString(), Shortcut: text);
	}
}
