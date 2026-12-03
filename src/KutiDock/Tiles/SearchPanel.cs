using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using KutiDock.Core;

namespace KutiDock.Tiles;

internal sealed class SearchPanel : Window
{
	private static SearchPanel _current;

	private readonly FrameworkElement _anchor;

	private readonly DockEdge _edge;

	private readonly Action<bool> _setEverything;

	private bool _everything;

	private readonly TextBox _box;

	private readonly ListBox _list;

	private readonly TextBlock _status;

	private EverythingClient _ev;

	private readonly DispatcherTimer _typing = new DispatcherTimer
	{
		Interval = TimeSpan.FromMilliseconds(120.0)
	};

	private readonly Border _rootBorder;

	private int _seq;

	private bool _closing;

	private int _retry;

	public static void Toggle(FrameworkElement anchor, DockEdge edge, bool everything, Action<bool> setEverything)
	{
		if (_current != null)
		{
			_current.Close();
			return;
		}
		_current = new SearchPanel(anchor, edge, everything, setEverything);
		_current.Show();
		_current.Activate();
		Native.Activate(new WindowInteropHelper(_current).Handle);
	}

	private SearchPanel(FrameworkElement anchor, DockEdge edge, bool everything, Action<bool> setEverything, bool interactive = true)
	{
		_anchor = anchor;
		_edge = edge;
		_everything = everything;
		_setEverything = setEverything;
		if (everything && interactive)
		{
			_ev = new EverythingClient();
		}
		base.WindowStyle = WindowStyle.None;
		base.AllowsTransparency = true;
		base.Background = Brushes.Transparent;
		base.ResizeMode = ResizeMode.NoResize;
		base.ShowInTaskbar = false;
		base.Topmost = true;
		base.Width = 440.0;
		base.SizeToContent = SizeToContent.Height;
		base.FontFamily = Theme.Font;
		base.Left = -32000.0;
		base.Top = -32000.0;
		_box = new TextBox
		{
			FontSize = 14.0,
			Foreground = Brushes.White,
			Background = Theme.B("#22FFFFFF"),
			BorderThickness = new Thickness(0.0),
			CaretBrush = Brushes.White,
			Padding = new Thickness(10.0, 7.0, 10.0, 7.0),
			Margin = new Thickness(0.0, 0.0, 0.0, 6.0),
			VerticalContentAlignment = VerticalAlignment.Center
		};
		_status = new TextBlock
		{
			Foreground = Theme.B("#9A9AA0"),
			FontSize = 11.0,
			Margin = new Thickness(4.0, 0.0, 4.0, 4.0)
		};
		_list = new ListBox
		{
			Background = Brushes.Transparent,
			BorderThickness = new Thickness(0.0),
			Foreground = Brushes.White,
			MaxHeight = 400.0,
			HorizontalContentAlignment = HorizontalAlignment.Stretch
		};
		VirtualizingPanel.SetIsVirtualizing(_list, value: false);
		ScrollViewer.SetHorizontalScrollBarVisibility(_list, ScrollBarVisibility.Disabled);
		_list.MouseLeftButtonUp += delegate
		{
			if (_list.SelectedItem is ListBoxItem { Tag: QuickHit tag })
			{
				Open(tag, Keyboard.Modifiers.HasFlag(ModifierKeys.Control));
			}
		};
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(4.0, 0.0, 4.0, 4.0)
		};
		Border border = Ui.MiniSwitch(everything, delegate(bool on)
		{
			SetEverything(on);
		});
		border.ToolTip = "Açıkken dosyalar Everything ile aranır (çalışmıyorsa arka planda başlatılır); kapalıyken Windows araması";
		DockPanel.SetDock(border, Dock.Right);
		dockPanel.Children.Add(border);
		dockPanel.Children.Add(new TextBlock
		{
			Text = "Everything",
			Foreground = Theme.B("#C8C8CE"),
			FontSize = 11.0,
			VerticalAlignment = VerticalAlignment.Center,
			HorizontalAlignment = HorizontalAlignment.Right,
			Margin = new Thickness(0.0, 0.0, 8.0, 0.0)
		});
		StackPanel child = new StackPanel
		{
			Children = 
			{
				(UIElement)_box,
				(UIElement)dockPanel,
				(UIElement)_status,
				(UIElement)_list
			}
		};
		_rootBorder = new Border
		{
			Background = Theme.B("#F21C1C1F"),
			BorderBrush = Theme.B("#33FFFFFF"),
			BorderThickness = new Thickness(1.0),
			CornerRadius = new CornerRadius(12.0),
			Padding = new Thickness(8.0),
			Width = 440.0,
			Child = child
		};
		base.Content = _rootBorder;
		if (!interactive)
		{
			return;
		}
		_box.TextChanged += delegate
		{
			_retry = 0;
			_typing.Stop();
			_typing.Start();
		};
		_typing.Tick += delegate
		{
			_typing.Stop();
			Search();
		};
		base.PreviewKeyDown += Keys;
		base.Deactivated += delegate
		{
			if (!_closing)
			{
				Close();
			}
		};
		base.ContentRendered += delegate
		{
			Place();
			_box.Focus();
			Anim.PopIn(this, _edge);
		};
		base.SizeChanged += delegate
		{
			Place();
		};
		Search();
		if (everything && !EverythingClient.Running)
		{
			StartEverything();
		}
	}

	private void SetEverything(bool on)
	{
		_everything = on;
		_setEverything?.Invoke(on);
		_box.Focus();
		if (on)
		{
			if (_ev == null)
			{
				_ev = new EverythingClient();
			}
			if (!EverythingClient.Running)
			{
				StartEverything();
				return;
			}
		}
		else
		{
			EverythingLauncher.StopIfStartedByDock();
		}
		Search();
	}

	private async void StartEverything()
	{
		_status.Text = "Everything arka planda başlatılıyor…";
		bool flag = await EverythingLauncher.EnsureRunning();
		if (!_closing && _everything)
		{
			if (!flag)
			{
				_status.Text = "Everything bulunamadı ya da başlatılamadı.";
			}
			else
			{
				Search();
			}
		}
	}

	private async void Search()
	{
		string q = _box.Text.Trim();
		int seq = ++_seq;
		if (_everything)
		{
			if (q.Length == 0)
			{
				_list.Items.Clear();
				_status.Text = "Everything ile ara · Enter aç · Ctrl+Enter klasörde göster · Esc kapat";
				return;
			}
			if (!EverythingClient.Running)
			{
				_list.Items.Clear();
				StartEverything();
				return;
			}
			EverythingIniSettings ini = EverythingClient.ReadIniSettings();
			List<SearchHit> list = await _ev.SearchExactAsync(q, ini);
			if (seq != _seq)
			{
				return;
			}
			if (list == null)
			{
				_list.Items.Clear();
				_status.Text = "Everything yanıt vermedi.";
				return;
			}
			if (EverythingPolicy.ShouldRetry(EverythingLauncher.DbLoaded(), list.Count, _retry))
			{
				_status.Text = "Everything veritabanı yükleniyor…";
				await Task.Delay(EverythingPolicy.RetryDelaysMs[_retry++]);
				if (seq == _seq && !_closing)
				{
					Search();
				}
				return;
			}
			_retry = 0;
			List<QuickHit> list2 = list.Select((SearchHit h) => new QuickHit(HitKind.File, h.Name, h.Folder, h.FullPath)).ToList();
			Show(list2, (list2.Count == 0) ? "Sonuç yok" : $"Everything ({list2.Count}) · Enter aç · Ctrl+Enter klasörde göster", $"Everything ({list2.Count})");
		}
		else if (q.Length == 0)
		{
			Show(WindowsSearch.Recent(8), "Son dosyalar");
		}
		else
		{
			List<QuickHit> appsQuick = WindowsSearch.Apps(q, 16).ToList();
			List<QuickHit> settingsQuick = WindowsSearch.Settings(q, 16).ToList();
			GroupedSearchResult grouped = WinSearch.BuildGroupedResults(q, appsQuick, settingsQuick, Array.Empty<IndexedDocument>());
			ShowGrouped(grouped);
			List<IndexedDocument> documents = await WindowsSearch.DocumentsAsync(q);
			if (seq == _seq)
			{
				GroupedSearchResult grouped2 = WinSearch.BuildGroupedResults(q, appsQuick, settingsQuick, documents);
				ShowGrouped(grouped2);
			}
		}
	}

	private void ShowGrouped(GroupedSearchResult grouped)
	{
		List<(string, QuickHit)> list = new List<(string, QuickHit)>();
		QuickHit bestMatch = grouped.BestMatch;
		if ((object)bestMatch != null)
		{
			list.Add(("En iyi eşleşme", bestMatch));
		}
		foreach (QuickHit app in grouped.Apps)
		{
			list.Add(("Uygulamalar", app));
		}
		foreach (QuickHit setting in grouped.Settings)
		{
			list.Add(("Ayarlar", setting));
		}
		foreach (QuickHit document in grouped.Documents)
		{
			list.Add(("Belgeler", document));
		}
		int selectedIndex = _list.SelectedIndex;
		_list.Items.Clear();
		_status.Text = ((list.Count == 0) ? "Sonuç yok" : "Enter aç · Ctrl+Enter klasörde göster · Esc kapat");
		string b = null;
		foreach (var (text, h) in list)
		{
			if (!string.Equals(text, b, StringComparison.Ordinal))
			{
				_list.Items.Add(new ListBoxItem
				{
					Content = new TextBlock
					{
						Text = text,
						Foreground = Theme.B("#9A9AA0"),
						FontSize = 11.0,
						FontWeight = FontWeights.SemiBold,
						Margin = new Thickness(2.0, 6.0, 0.0, 2.0)
					},
					IsEnabled = false,
					Focusable = false
				});
				b = text;
			}
			AddHitRow(h);
		}
		Select((selectedIndex >= 0 && selectedIndex < _list.Items.Count) ? selectedIndex : 0, 1);
	}

	private void Show(List<QuickHit> hits, string header, string groupLabelOverride = null)
	{
		int selectedIndex = _list.SelectedIndex;
		_list.Items.Clear();
		_status.Text = header ?? ((hits.Count == 0) ? "Sonuç yok" : "Enter aç · Ctrl+Enter klasörde göster · Esc kapat");
		if (groupLabelOverride != null && hits.Count > 0)
		{
			_list.Items.Add(new ListBoxItem
			{
				Content = new TextBlock
				{
					Text = groupLabelOverride,
					Foreground = Theme.B("#9A9AA0"),
					FontSize = 11.0,
					FontWeight = FontWeights.SemiBold,
					Margin = new Thickness(2.0, 6.0, 0.0, 2.0)
				},
				IsEnabled = false,
				Focusable = false
			});
		}
		HitKind? hitKind = null;
		foreach (QuickHit hit in hits)
		{
			if (header == null && groupLabelOverride == null && hit.Kind != hitKind)
			{
				ItemCollection items = _list.Items;
				ListBoxItem listBoxItem = new ListBoxItem();
				ListBoxItem listBoxItem2 = listBoxItem;
				TextBlock textBlock = new TextBlock();
				TextBlock textBlock2 = textBlock;
				textBlock2.Text = hit.Kind switch
				{
					HitKind.BestMatch => "En iyi eşleşme", 
					HitKind.App => "Uygulamalar", 
					HitKind.Setting => "Ayarlar", 
					_ => "Belgeler", 
				};
				textBlock.Foreground = Theme.B("#9A9AA0");
				textBlock.FontSize = 11.0;
				textBlock.Margin = new Thickness(2.0, 6.0, 0.0, 0.0);
				listBoxItem2.Content = textBlock;
				listBoxItem.IsEnabled = false;
				listBoxItem.Focusable = false;
				items.Add(listBoxItem);
				hitKind = hit.Kind;
			}
			AddHitRow(hit);
		}
		Select((selectedIndex >= 0 && selectedIndex < _list.Items.Count) ? selectedIndex : 0, 1);
	}

	private void AddHitRow(QuickHit h)
	{
		ImageSource imageSource = ((h.Kind == HitKind.Setting) ? null : ShellIcons.Get(h.Target, 32));
		Image element = new Image
		{
			Width = 20.0,
			Height = 20.0,
			Margin = new Thickness(0.0, 0.0, 10.0, 0.0),
			Source = (imageSource ?? ShellIcons.Generic),
			VerticalAlignment = VerticalAlignment.Center
		};
		StackPanel stackPanel = new StackPanel();
		stackPanel.Children.Add(new TextBlock
		{
			Text = h.Name,
			Foreground = Brushes.White,
			FontSize = 13.0,
			TextTrimming = TextTrimming.CharacterEllipsis
		});
		if (h.Detail.Length > 0)
		{
			stackPanel.Children.Add(new TextBlock
			{
				Text = h.Detail,
				Foreground = Theme.B("#9A9AA0"),
				FontSize = 11.0,
				TextTrimming = TextTrimming.CharacterEllipsis
			});
		}
		DockPanel dockPanel = new DockPanel
		{
			Margin = new Thickness(2.0, 3.0, 2.0, 3.0)
		};
		DockPanel.SetDock(element, Dock.Left);
		dockPanel.Children.Add(element);
		dockPanel.Children.Add(stackPanel);
		_list.Items.Add(new ListBoxItem
		{
			Content = dockPanel,
			Tag = h,
			ToolTip = h.Target,
			Cursor = Cursors.Hand
		});
	}

	public static async Task<RenderTargetBitmap> RenderOffscreenAsync(string query, double scale = 1.0)
	{
		SearchPanel panel = new SearchPanel(null, DockEdge.Alt, everything: false, null, interactive: false);
		panel._box.Text = query ?? "";
		panel.ShowGrouped(await WindowsSearch.SearchGroupedAsync(query ?? ""));
		panel._box.ApplyTemplate();
		panel._rootBorder.Measure(new Size(440.0, double.PositiveInfinity));
		Size desiredSize = panel._rootBorder.DesiredSize;
		panel._rootBorder.Arrange(new Rect(0.0, 0.0, desiredSize.Width, desiredSize.Height));
		panel._rootBorder.UpdateLayout();
		panel._rootBorder.Measure(new Size(440.0, double.PositiveInfinity));
		panel._rootBorder.Arrange(new Rect(0.0, 0.0, panel._rootBorder.DesiredSize.Width, panel._rootBorder.DesiredSize.Height));
		panel._rootBorder.UpdateLayout();
		Size desiredSize2 = panel._rootBorder.DesiredSize;
		int pixelWidth = Math.Max(1, (int)Math.Ceiling(desiredSize2.Width * scale));
		int pixelHeight = Math.Max(1, (int)Math.Ceiling(desiredSize2.Height * scale));
		RenderTargetBitmap renderTargetBitmap = new RenderTargetBitmap(pixelWidth, pixelHeight, 96.0 * scale, 96.0 * scale, PixelFormats.Pbgra32);
		renderTargetBitmap.Render(panel._rootBorder);
		return renderTargetBitmap;
	}

	private void Select(int i, int dir)
	{
		while (i >= 0 && i < _list.Items.Count && _list.Items[i] is ListBoxItem { IsEnabled: false })
		{
			i += dir;
		}
		if (i >= 0 && i < _list.Items.Count)
		{
			_list.SelectedIndex = i;
			_list.ScrollIntoView(_list.SelectedItem);
		}
	}

	private void Keys(object sender, KeyEventArgs e)
	{
		switch (e.Key)
		{
		case Key.Escape:
			Close();
			e.Handled = true;
			break;
		case Key.Down:
			Select(_list.SelectedIndex + 1, 1);
			e.Handled = true;
			break;
		case Key.Up:
			Select(_list.SelectedIndex - 1, -1);
			e.Handled = true;
			break;
		case Key.Return:
			if (_list.SelectedItem is ListBoxItem { Tag: QuickHit tag })
			{
				Open(tag, Keyboard.Modifiers.HasFlag(ModifierKeys.Control));
			}
			e.Handled = true;
			break;
		}
	}

	private void Open(QuickHit h, bool inFolder)
	{
		try
		{
			ProcessStartInfo obj = ((inFolder && h.Kind == HitKind.File) ? new ProcessStartInfo("explorer.exe", "/select,\"" + h.Target + "\"") : new ProcessStartInfo(h.Target));
			obj.UseShellExecute = true;
			Process.Start(obj);
		}
		catch (Exception)
		{
		}
		Close();
	}

	private void Place()
	{
		if (_anchor.IsVisible)
		{
			Point point = _anchor.PointToScreen(new Point(0.0, 0.0));
			Point point2 = _anchor.PointToScreen(new Point(_anchor.ActualWidth, _anchor.ActualHeight));
			DpiScale dpi = VisualTreeHelper.GetDpi(this);
			Rect rect = Native.WorkAreaDipAt((point.X + point2.X) / 2.0, (point.Y + point2.Y) / 2.0, dpi.DpiScaleX, dpi.DpiScaleY);
			(base.Left, base.Top) = DockLayout.Popup(_edge, point.X / dpi.DpiScaleX, point.Y / dpi.DpiScaleY, (point2.X - point.X) / dpi.DpiScaleX, (point2.Y - point.Y) / dpi.DpiScaleY, base.ActualWidth, base.ActualHeight, 10.0, rect.X, rect.Y, rect.Width, rect.Height);
		}
	}

	protected override void OnClosing(CancelEventArgs e)
	{
		_closing = true;
		base.OnClosing(e);
	}

	protected override void OnClosed(EventArgs e)
	{
		_typing.Stop();
		_ev?.Dispose();
		if (_current == this)
		{
			_current = null;
		}
		base.OnClosed(e);
	}
}
