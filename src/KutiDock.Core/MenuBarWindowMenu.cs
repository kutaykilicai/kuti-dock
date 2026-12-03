using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace KutiDock.Core;

public static class MenuBarWindowMenu
{
	public static List<MenuBarWindowActionItem> For(string? appName, bool isDesktop, bool isZoomed, bool hasWindow)
	{
		string text = MenuBarLayoutModel.TruncateAppName(appName, 24);
		Span<MenuBarWindowActionItem> span;
		int num2;
		int num;
		if (isDesktop || !hasWindow)
		{
			num = 8;
			List<MenuBarWindowActionItem> list = new List<MenuBarWindowActionItem>(num);
			CollectionsMarshal.SetCount(list, num);
			span = CollectionsMarshal.AsSpan(list);
			num2 = 0;
			span[num2] = new MenuBarWindowActionItem("Yeni Gezgin penceresi", MenuBarWindowActionKind.OpenExplorer);
			num2++;
			span[num2] = MenuBarWindowActionItem.SeparatorItem;
			num2++;
			span[num2] = new MenuBarWindowActionItem("Masaüstü", MenuBarWindowActionKind.OpenFolder, "shell:Desktop");
			num2++;
			span[num2] = new MenuBarWindowActionItem("İndirilenler", MenuBarWindowActionKind.OpenFolder, "shell:Downloads");
			num2++;
			span[num2] = new MenuBarWindowActionItem("Bu Bilgisayar", MenuBarWindowActionKind.OpenFolder, "shell:MyComputerFolder");
			num2++;
			span[num2] = new MenuBarWindowActionItem("Geri Dönüşüm Kutusu", MenuBarWindowActionKind.OpenFolder, "shell:RecycleBinFolder");
			num2++;
			span[num2] = MenuBarWindowActionItem.SeparatorItem;
			num2++;
			span[num2] = new MenuBarWindowActionItem("Görev Yöneticisi", MenuBarWindowActionKind.OpenTaskManager, null, "Ctrl+Shift+Esc");
			num2++;
			return list;
		}
		num2 = 13;
		List<MenuBarWindowActionItem> list2 = new List<MenuBarWindowActionItem>(num2);
		CollectionsMarshal.SetCount(list2, num2);
		span = CollectionsMarshal.AsSpan(list2);
		num = 0;
		span[num] = new MenuBarWindowActionItem("Küçült", MenuBarWindowActionKind.Minimize);
		num++;
		span[num] = new MenuBarWindowActionItem(isZoomed ? "Önceki boyuta döndür" : "Büyüt", MenuBarWindowActionKind.ToggleMaximize);
		num++;
		span[num] = new MenuBarWindowActionItem("Sola yasla", MenuBarWindowActionKind.SnapLeft, "Win+Left", "Win+Sol");
		num++;
		span[num] = new MenuBarWindowActionItem("Sağa yasla", MenuBarWindowActionKind.SnapRight, "Win+Right", "Win+Sağ");
		num++;
		span[num] = MenuBarWindowActionItem.SeparatorItem;
		num++;
		span[num] = new MenuBarWindowActionItem("Pencereyi kapat", MenuBarWindowActionKind.CloseWindow, null, "Alt+F4", IsDestructive: true);
		num++;
		span[num] = MenuBarWindowActionItem.SeparatorItem;
		num++;
		span[num] = new MenuBarWindowActionItem(text + " hakkında…", MenuBarWindowActionKind.About);
		num++;
		span[num] = new MenuBarWindowActionItem("Dosya konumunu göster", MenuBarWindowActionKind.RevealLocation);
		num++;
		span[num] = new MenuBarWindowActionItem("Tüm pencerelerini küçült", MenuBarWindowActionKind.HideAllAppWindows);
		num++;
		span[num] = new MenuBarWindowActionItem("Diğerlerini gizle", MenuBarWindowActionKind.HideOthers);
		num++;
		span[num] = MenuBarWindowActionItem.SeparatorItem;
		num++;
		span[num] = new MenuBarWindowActionItem(text + " uygulamasından çık", MenuBarWindowActionKind.QuitApp, null, null, IsDestructive: true);
		num++;
		return list2;
	}
}
