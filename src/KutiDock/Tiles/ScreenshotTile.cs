using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using KutiDock.Core;
using Microsoft.Win32;

namespace KutiDock.Tiles;

internal sealed class ScreenshotTile : Tile
{
	public override string Id => "screenshot";

	public ScreenshotTile(Services s, Theme t)
		: base(s, t)
	{
		base.Width = 50.0 * K;
		base.Padding = new Thickness(0.0);
		Child = Ui.Glyph("M7,2H13L14.5,4H18A2,2 0 0 1 20,6V16A2,2 0 0 1 18,18H2A2,2 0 0 1 0,16V6A2,2 0 0 1 2,4H5.5Z M10,6.5A4.5,4.5 0 1 0 10.01,6.5Z M10,8.5A2.5,2.5 0 1 1 9.99,8.5Z", t.Fg, 18.0 * K);
		base.ToolTip = "Ekran görüntüsü (ShareX): tıkla = bölge, sağ tık = diğer seçenekler";
		OnClick(delegate
		{
			Capture(ShareXCapture.Bolge);
		});
		Ui.PressEffect(this);
		ContextMenu m = new ContextMenu();
		OutsideCloser.Attach(m, S.Settings.Edge);
		Add("Bölge seç", delegate
		{
			Capture(ShareXCapture.Bolge);
		});
		Add("Etkin pencere", delegate
		{
			Capture(ShareXCapture.Pencere);
		});
		Add("Etkin monitör", delegate
		{
			Capture(ShareXCapture.Monitor);
		});
		Add("Tüm ekran", delegate
		{
			Capture(ShareXCapture.TamEkran);
		});
		Add("Son bölge", delegate
		{
			Capture(ShareXCapture.SonBolge);
		});
		m.Items.Add(new Separator());
		Add("ShareX'i aç", delegate
		{
			string text = Path();
			if (text != null)
			{
				Tile.Run(text);
			}
		});
		base.ContextMenu = m;
		void Add(string h, Action a)
		{
			MenuItem menuItem = new MenuItem
			{
				Header = h
			};
			menuItem.Click += delegate
			{
				a();
			};
			m.Items.Add(menuItem);
		}
	}

	private string Path()
	{
		string[] candidates = new string[4]
		{
			System.IO.Path.Combine(pf(Environment.SpecialFolder.ProgramFiles), "ShareX", "ShareX.exe"),
			System.IO.Path.Combine(pf(Environment.SpecialFolder.ProgramFilesX86), "ShareX", "ShareX.exe"),
			System.IO.Path.Combine(pf(Environment.SpecialFolder.LocalApplicationData), "Programs", "ShareX", "ShareX.exe"),
			RegistryInstallPath()
		};
		return ShareX.Find(S.Settings.ShareXPath, candidates, File.Exists);
		static string pf(Environment.SpecialFolder f)
		{
			return Environment.GetFolderPath(f);
		}
	}

	private static string RegistryInstallPath()
	{
		try
		{
			RegistryKey[] array = new RegistryKey[2]
			{
				Registry.LocalMachine,
				Registry.CurrentUser
			};
			for (int i = 0; i < array.Length; i++)
			{
				using RegistryKey registryKey = array[i].OpenSubKey("SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Uninstall\\ShareX_is1");
				if (registryKey?.GetValue("InstallLocation") is string path)
				{
					return System.IO.Path.Combine(path, "ShareX.exe");
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private void Capture(ShareXCapture c)
	{
		string text = Path();
		if (text == null)
		{
			MessageBox.Show("ShareX bulunamadı. Ayarlar > Ekran görüntüsü bölümüne ShareX.exe yolunu yaz.", "Kuti Dock");
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo(text, ShareX.Args(c))
			{
				UseShellExecute = false
			});
		}
		catch (Exception)
		{
		}
	}

	public override void Refresh()
	{
	}
}
