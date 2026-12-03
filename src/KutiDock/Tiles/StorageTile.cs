using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal sealed class StorageTile : Tile
{
	private readonly TextBlock _name;

	private readonly TextBlock _free;

	private readonly Bar _bar;

	private Popup _popup;

	private EverythingClient _ev;

	private int _seq;

	public override string Id => "storage";

	public StorageTile(Services s, Theme t)
		: base(s, t)
	{
		System.Windows.Shapes.Path path = Ui.Glyph("M2,4H18A2,2 0 0 1 20,6V14A2,2 0 0 1 18,16H2A2,2 0 0 1 0,14V6A2,2 0 0 1 2,4Z M15,9A1.5,1.5 0 1 0 15.01,9Z", t.FgDim, 18.0 * K);
		path.Margin = new Thickness(0.0, 0.0, 8.0 * K, 0.0);
		_name = Txt("", 10.0, dim: false, FontWeights.SemiBold);
		_free = Txt("", 10.0, dim: true);
		DockPanel dockPanel = new DockPanel
		{
			Width = 116.0 * K
		};
		DockPanel.SetDock(_free, Dock.Right);
		dockPanel.Children.Add(_free);
		dockPanel.Children.Add(_name);
		_bar = new Bar
		{
			Width = 116.0 * K,
			Height = 5.0 * K,
			Margin = new Thickness(0.0, 4.0 * K, 0.0, 0.0),
			Track = t.Track
		};
		Child = Tile.Row(path, Tile.Col(dockPanel, _bar));
		OnClick(ShowAll);
	}

	private static DriveInfo SystemDrive(List<DriveInfo> d)
	{
		string sys = System.IO.Path.GetPathRoot(Environment.SystemDirectory);
		return d.FirstOrDefault((DriveInfo x) => string.Equals(x.Name, sys, StringComparison.OrdinalIgnoreCase)) ?? d.FirstOrDefault();
	}

	public override void Refresh()
	{
		DriveInfo driveInfo = SystemDrive(S.Drives);
		if (driveInfo == null)
		{
			_name.Text = "Disk";
			_free.Text = "—";
			return;
		}
		try
		{
			double num = 1.0 - (double)driveInfo.AvailableFreeSpace / (double)driveInfo.TotalSize;
			_name.Text = driveInfo.Name.TrimEnd('\\');
			_free.Text = Format.Bytes(driveInfo.AvailableFreeSpace) + " boş";
			_bar.Value = num;
			_bar.Fill = Fill(num);
			_bar.InvalidateVisual();
			base.ToolTip = $"{Label(driveInfo)}: {Format.Bytes(driveInfo.TotalSize - driveInfo.AvailableFreeSpace)} / {Format.Bytes(driveInfo.TotalSize)} dolu (%{num * 100.0:0}). Tıkla: tüm diskler";
		}
		catch (Exception)
		{
		}
	}

	private static Brush Fill(double used)
	{
		if (!(used >= 0.9))
		{
			if (!(used >= 0.75))
			{
				return Theme.Accent;
			}
			return Theme.Orange;
		}
		return Theme.Red;
	}

	private static string Label(DriveInfo d)
	{
		try
		{
			return string.IsNullOrWhiteSpace(d.VolumeLabel) ? d.Name.TrimEnd('\\') : (d.VolumeLabel + " (" + d.Name.TrimEnd('\\') + ")");
		}
		catch (Exception)
		{
			return d.Name;
		}
	}

	private void ShowAll()
	{
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(Ui.Text("Diskler", 15.0, Brushes.White, FontWeights.SemiBold));
		foreach (DriveInfo drife in S.Drives)
		{
			try
			{
				double num = 1.0 - (double)drife.AvailableFreeSpace / (double)drife.TotalSize;
				StackPanel stackPanel2 = new StackPanel
				{
					Margin = new Thickness(0.0, 10.0, 0.0, 0.0),
					Cursor = Cursors.Hand,
					Background = Brushes.Transparent
				};
				DockPanel dockPanel = new DockPanel();
				TextBlock element = Ui.Text(Format.Bytes(drife.AvailableFreeSpace) + " boş / " + Format.Bytes(drife.TotalSize), 11.0, Theme.B("#99F5F5F7"));
				DockPanel.SetDock(element, Dock.Right);
				dockPanel.Children.Add(element);
				dockPanel.Children.Add(Ui.Text(Label(drife), 12.0, Brushes.White, FontWeights.SemiBold));
				stackPanel2.Children.Add(dockPanel);
				stackPanel2.Children.Add(new Bar
				{
					Height = 6.0,
					Value = num,
					Fill = Fill(num),
					Track = Theme.B("#33FFFFFF"),
					Margin = new Thickness(0.0, 4.0, 0.0, 0.0)
				});
				string path = drife.Name;
				stackPanel2.ToolTip = "Tıkla: klasör boyutları · Sağ tık: Explorer'da aç";
				stackPanel2.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
				{
					_ = ShowFolder(path);
					e.Handled = true;
				};
				stackPanel2.MouseRightButtonUp += delegate(object _, MouseButtonEventArgs e)
				{
					_popup.IsOpen = false;
					Tile.Run("explorer.exe", "\"" + path + "\"");
					e.Handled = true;
				};
				stackPanel.Children.Add(stackPanel2);
			}
			catch (Exception)
			{
			}
		}
		stackPanel.Children.Add(Pop.Link("Depolama ayarları", delegate
		{
			_popup.IsOpen = false;
			Tile.Run("ms-settings:storagesense");
		}));
		if (_popup != null)
		{
			_popup.IsOpen = false;
		}
		_popup = Pop.Make(this, stackPanel, S.Settings.Edge);
		_popup.MinWidth = 300.0;
		_popup.IsOpen = true;
	}

	private void SetContent(UIElement c)
	{
		if (_popup?.Child is Border border)
		{
			border.Child = c;
		}
	}

	private async Task ShowFolder(string path)
	{
		int seq = ++_seq;
		DockPanel dockPanel = new DockPanel();
		Border border = new Border
		{
			Child = Ui.Text("‹ Geri", 12.0, Theme.Accent, FontWeights.SemiBold),
			Cursor = Cursors.Hand,
			Background = Brushes.Transparent,
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0)
		};
		string parent = FolderSizes.Parent(path);
		border.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			if (parent == null)
			{
				ShowAllContent();
			}
			else
			{
				_ = ShowFolder(parent);
			}
			e.Handled = true;
		};
		Border border2 = new Border
		{
			Child = Ui.Text("Explorer'da aç", 11.0, Theme.Accent),
			Cursor = Cursors.Hand,
			Background = Brushes.Transparent,
			Margin = new Thickness(10.0, 0.0, 0.0, 0.0)
		};
		border2.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs e)
		{
			_popup.IsOpen = false;
			Tile.Run("explorer.exe", "\"" + path + "\"");
			e.Handled = true;
		};
		DockPanel.SetDock(border, Dock.Left);
		DockPanel.SetDock(border2, Dock.Right);
		dockPanel.Children.Add(border);
		dockPanel.Children.Add(border2);
		dockPanel.Children.Add(Ui.Text(path, 13.0, Brushes.White, FontWeights.SemiBold, 250.0));
		TextBlock status = Ui.Text("Hesaplanıyor…", 11.0, Theme.B("#99F5F5F7"));
		status.Margin = new Thickness(0.0, 6.0, 0.0, 0.0);
		StackPanel list = new StackPanel();
		ScrollViewer element = new ScrollViewer
		{
			Content = list,
			MaxHeight = 380.0,
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
			Margin = new Thickness(0.0, 6.0, 0.0, 0.0)
		};
		StackPanel content = new StackPanel
		{
			Width = 340.0,
			Children = 
			{
				(UIElement)dockPanel,
				(UIElement)status,
				(UIElement)element
			}
		};
		SetContent(content);
		if (!EverythingClient.Running)
		{
			status.Text = "Everything çalışmıyor (Kuti Dock onu başlatmaz).";
			return;
		}
		if (_ev == null)
		{
			_ev = new EverythingClient();
		}
		string root = path.TrimEnd('\\') + "\\";
		bool approx = false;
		List<(string Name, string Folder, long Size, bool IsFolder)> direct = await _ev.Sized("parent:\"" + ((root.Length <= 3) ? root : root.TrimEnd('\\')) + "\"", 500);
		if (seq != _seq)
		{
			return;
		}
		if (direct == null)
		{
			status.Text = "Everything yanıt vermedi.";
			return;
		}
		List<FolderEntry> entries;
		if (direct.Any(((string Name, string Folder, long Size, bool IsFolder) d) => d.IsFolder && d.Size > 0))
		{
			entries = (from d in (from d in direct
					where d.Size > 0
					orderby d.Size descending
					select d).Take(30)
				select new FolderEntry(d.Name, root + d.Name, d.Size, d.IsFolder, 0)).ToList();
		}
		else
		{
			long min = ((root.Length <= 3) ? 8388608 : 262144);
			List<(string, string, long, bool)> list2 = await _ev.Sized(FolderSizes.Query(root, min), 60000);
			if (seq != _seq)
			{
				return;
			}
			if (list2 == null)
			{
				status.Text = "Everything yanıt vermedi.";
				return;
			}
			entries = FolderSizes.Aggregate(root, list2.Select<(string, string, long, bool), (string, string, long)>(((string Name, string Folder, long Size, bool IsFolder) f) => (Folder: f.Folder, Name: f.Name, Size: f.Size)));
			foreach (var item in direct.Where(((string Name, string Folder, long Size, bool IsFolder) d) => d.IsFolder && !entries.Any((FolderEntry e) => e.Name.Equals(d.Name, StringComparison.OrdinalIgnoreCase))).Take(40))
			{
				entries.Add(new FolderEntry(item.Name, root + item.Name, 0L, IsFolder: true, 0));
			}
			approx = true;
			status.Text = "Yaklaşık: " + Format.Bytes(min) + " üstü dosyalar sayıldı · Everything";
		}
		if (!approx)
		{
			status.Text = "Everything klasör boyutları";
		}
		if (entries.Count == 0)
		{
			status.Text = "Bu klasörde gösterilecek öğe yok.";
			return;
		}
		long num = Math.Max(1L, entries.Max((FolderEntry e) => e.Bytes));
		foreach (FolderEntry item2 in entries)
		{
			StackPanel stackPanel = new StackPanel
			{
				Margin = new Thickness(0.0, 4.0, 6.0, 0.0),
				Background = Brushes.Transparent,
				Cursor = (item2.IsFolder ? Cursors.Hand : Cursors.Arrow)
			};
			DockPanel dockPanel2 = new DockPanel();
			TextBlock element2 = Ui.Text((item2.Bytes > 0) ? Format.Bytes(item2.Bytes) : "—", 11.0, Theme.B("#99F5F5F7"));
			DockPanel.SetDock(element2, Dock.Right);
			dockPanel2.Children.Add(element2);
			dockPanel2.Children.Add(Ui.Text((item2.IsFolder ? "\ud83d\udcc1 " : "") + item2.Name, 12.0, Brushes.White, null, 250.0));
			stackPanel.Children.Add(dockPanel2);
			stackPanel.Children.Add(new Bar
			{
				Height = 4.0,
				Value = (double)item2.Bytes / (double)num,
				Fill = Theme.Accent,
				Track = Theme.B("#22FFFFFF"),
				Margin = new Thickness(0.0, 3.0, 0.0, 0.0)
			});
			string full = item2.FullPath;
			bool folder = item2.IsFolder;
			stackPanel.ToolTip = full + (folder ? "\nTıkla: içine gir · Sağ tık: Explorer'da aç" : "\nSağ tık: klasörde göster");
			if (folder)
			{
				stackPanel.MouseLeftButtonUp += delegate(object _, MouseButtonEventArgs ev)
				{
					_ = ShowFolder(full);
					ev.Handled = true;
				};
			}
			stackPanel.MouseRightButtonUp += delegate(object _, MouseButtonEventArgs ev)
			{
				_popup.IsOpen = false;
				Tile.Run("explorer.exe", folder ? ("\"" + full + "\"") : ("/select,\"" + full + "\""));
				ev.Handled = true;
			};
			list.Children.Add(stackPanel);
		}
	}

	private void ShowAllContent()
	{
		_seq++;
		ShowAll();
	}
}
